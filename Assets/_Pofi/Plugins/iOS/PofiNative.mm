// Pofi Adası — iOS yerel yardımcıları (TestFlight / App Store derlemesi).
// PofiHapticIOS: hafif/orta dokunsal darbe (UIImpactFeedbackGenerator); WebGL'deki PofiHaptics.jslib'in iOS karşılığı.
// PofiAudioPlayback: ses oturumu "playback" — iPhone sessiz düğmesi açıkken de müzik/efekt duyulur (WebGL'deki audioSession ile aynı karar).
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>

extern "C" void PofiHapticIOS(int strength)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackStyle style = strength > 15 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        [g prepare];
        [g impactOccurred];
    });
}

// ---- Sesin sürekliliği (26 Aralık 2026) ----
// Görüşme, Siri ya da alarm oturumu kapatır. Oyun ekranda kaldıysa (kulaklıktan açılan görüşme) uygulama "arkaya gidip gelmez", Unity de
// sesini yeniden açmaz. Kesinti bitince oturum yeniden açılır ve Unity'nin ses motoru uyandırılır; hat henüz bırakılmadıysa birkaç kez denenir.
#include "UnityInterface.h"

static int gPofiAudioTurn = 0;            // yeni deneme eskisini geçersiz kılar
static bool gPofiAudioCall = false;       // kesinti sürüyor ya da oturum açılamıyor (hat meşgul)
static bool gPofiAudioChain = false;      // kesinti sonrası deneme zinciri sürüyor
static bool gPofiAudioLost = false;       // ses hizmeti baştan başladı: motor yeniden kurulmalı

static BOOL PofiAudioOpen()
{
    NSError *err = nil;
    AVAudioSession *s = [AVAudioSession sharedInstance];
    [s setCategory:AVAudioSessionCategoryPlayback withOptions:AVAudioSessionCategoryOptionMixWithOthers error:&err];
    err = nil;
    return [s setActive:YES error:&err] && err == nil;
}

static void PofiAudioTry(int left, int turn)
{
    if (turn != gPofiAudioTurn) return;
    if (PofiAudioOpen())
    {
        gPofiAudioCall = false; gPofiAudioChain = false;
        UnitySetAudioSessionActive(0);
        UnitySetAudioSessionActive(1);    // ses motoru uyanır; oturumun türünü kendi ayarına çevirebilir
        PofiAudioOpen();
        return;
    }
    gPofiAudioCall = true;            // hat hâlâ meşgul: ses motoru boşuna yeniden kurulmaz
    if (left <= 0) { gPofiAudioChain = false; return; }
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.7 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ PofiAudioTry(left - 1, turn); });
}

static void PofiAudioWatch()
{
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        NSNotificationCenter *c = [NSNotificationCenter defaultCenter];
        NSOperationQueue *q = [NSOperationQueue mainQueue];
        [c addObserverForName:AVAudioSessionInterruptionNotification object:nil queue:q usingBlock:^(NSNotification *n) {
            NSUInteger type = [n.userInfo[AVAudioSessionInterruptionTypeKey] unsignedIntegerValue];
            gPofiAudioCall = type == AVAudioSessionInterruptionTypeBegan;
            ++gPofiAudioTurn; gPofiAudioChain = !gPofiAudioCall;      // yeni kesinti, eskisinin bekleyen denemelerini durdurur
            if (gPofiAudioChain) PofiAudioTry(8, gPofiAudioTurn);
        }];
        [c addObserverForName:AVAudioSessionMediaServicesWereResetNotification object:nil queue:q usingBlock:^(NSNotification *n) { gPofiAudioLost = true; }];
        [c addObserverForName:UIApplicationDidBecomeActiveNotification object:nil queue:q usingBlock:^(NSNotification *n) { gPofiAudioCall = false; }];
    });
}

extern "C" void PofiAudioPlayback()
{
    PofiAudioWatch();
    PofiAudioOpen();
}

extern "C" void PofiAudioRevive() { if (!gPofiAudioChain) PofiAudioTry(0, ++gPofiAudioTurn); }

// 1: görüşme / kesinti sürüyor · 2: ses motoru yeniden kurulmalı (okununca sıfırlanır)
extern "C" int PofiAudioState()
{
    int s = (gPofiAudioCall ? 1 : 0) | (gPofiAudioLost ? 2 : 0);
    gPofiAudioLost = false;
    return s;
}

// Yalnız deneme (benzetim): görüşme gelmiş gibi sesi keser.
extern "C" void PofiAudioCut() { UnitySetAudioSessionActive(0); }

// PofiKeychain*: oturum yenileme belirteci iOS Keychain'de (güvenlik denetimi M4; PlayerPrefs yedeklere düz yazı düşer).
// Erişim: cihaz ilk açıldıktan sonra, YALNIZ BU CİHAZ (yedekle başka cihaza taşınmaz). Saf CoreFoundation (ARC'den bağımsız).
#import <Security/Security.h>
#include <string.h>
#include <stdlib.h>

static CFMutableDictionaryRef PofiKcQuery(const char *key)
{
    CFMutableDictionaryRef q = CFDictionaryCreateMutable(kCFAllocatorDefault, 0, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
    CFStringRef account = CFStringCreateWithCString(kCFAllocatorDefault, key, kCFStringEncodingUTF8);
    CFDictionarySetValue(q, kSecClass, kSecClassGenericPassword);
    CFDictionarySetValue(q, kSecAttrService, CFSTR("pofi.session"));
    CFDictionarySetValue(q, kSecAttrAccount, account);
    CFRelease(account);
    return q;
}

extern "C" int PofiKeychainSet(const char *key, const char *value)
{
    if (key == NULL || value == NULL) return 0;
    CFMutableDictionaryRef q = PofiKcQuery(key);
    SecItemDelete(q);
    CFDataRef data = CFDataCreate(kCFAllocatorDefault, (const UInt8 *)value, (CFIndex)strlen(value));
    CFDictionarySetValue(q, kSecValueData, data);
    CFDictionarySetValue(q, kSecAttrAccessible, kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly);
    OSStatus st = SecItemAdd(q, NULL);
    CFRelease(data);
    CFRelease(q);
    return st == errSecSuccess ? 1 : 0;
}

// Unity dönen char* dizgisini kendisi free() eder: malloc ile kopyalanır.
extern "C" char *PofiKeychainGet(const char *key)
{
    if (key == NULL) return NULL;
    CFMutableDictionaryRef q = PofiKcQuery(key);
    CFDictionarySetValue(q, kSecReturnData, kCFBooleanTrue);
    CFDictionarySetValue(q, kSecMatchLimit, kSecMatchLimitOne);
    CFTypeRef result = NULL;
    OSStatus st = SecItemCopyMatching(q, &result);
    CFRelease(q);
    if (st != errSecSuccess || result == NULL) return NULL;
    CFDataRef data = (CFDataRef)result;
    CFIndex len = CFDataGetLength(data);
    char *out = (char *)malloc((size_t)len + 1);
    if (out != NULL)
    {
        memcpy(out, CFDataGetBytePtr(data), (size_t)len);
        out[len] = 0;
    }
    CFRelease(result);
    return out;
}

extern "C" void PofiKeychainDelete(const char *key)
{
    if (key == NULL) return;
    CFMutableDictionaryRef q = PofiKcQuery(key);
    SecItemDelete(q);
    CFRelease(q);
}

// PofiQrScan: giriş ekranında QR okuma (26 Ekim 2026; ortak akislar.md §2.0). Yalnız AVFoundation (ek kütüphane yok): tam ekran
// kamera önizlemesi, ortada kılavuz kare, altta "Vazgeç". Giriş kodunun QR'ı okununca kamera kapanır (başka QR: ipucu yazılır, aramayı sürdürür), metin Unity'ye gider
// (UnitySendMessage → <alıcı>.OnQrScanned). Vazgeç / izin yok → <alıcı>.OnQrCancel("cancel" | "denied" | "nocamera").
// Görüntü hiçbir yere kaydedilmez ya da gönderilmez. ARC açık ya da kapalı derlenebilir (retain/release çağrısı yok).
#include "UnityInterface.h"

@interface PofiQrController : UIViewController <AVCaptureMetadataOutputObjectsDelegate>
@property (nonatomic, strong) AVCaptureSession *session;
@property (nonatomic, strong) AVCaptureVideoPreviewLayer *preview;
@property (nonatomic, strong) UIView *frameView;
@property (nonatomic, copy) NSString *receiver;
@property (nonatomic, copy) NSString *titleText;
@property (nonatomic, copy) NSString *cancelText;
@property (nonatomic, copy) NSString *hintText;     // başka bir QR görülünce başlığın yerine yazılır
@property (nonatomic, assign) BOOL finished;
@property (nonatomic, copy) NSString *failReason;   // viewDidLoad'da kurulamadıysa: sunum bitince (viewDidAppear) kapanır
@end

static PofiQrController *gPofiQr = nil;   // gösterilirken canlı tut

@implementation PofiQrController

- (UIInterfaceOrientationMask)supportedInterfaceOrientations { return UIInterfaceOrientationMaskLandscape; }
- (BOOL)prefersStatusBarHidden { return YES; }

- (void)viewDidLoad
{
    [super viewDidLoad];
    self.view.backgroundColor = [UIColor blackColor];
    AVCaptureDevice *dev = [AVCaptureDevice defaultDeviceWithMediaType:AVMediaTypeVideo];
    if (dev == nil) { self.failReason = @"nocamera"; return; }
    NSError *err = nil;
    AVCaptureDeviceInput *input = [AVCaptureDeviceInput deviceInputWithDevice:dev error:&err];
    if (input == nil) { self.failReason = @"denied"; return; }
    self.session = [[AVCaptureSession alloc] init];
    if ([self.session canAddInput:input]) [self.session addInput:input];
    AVCaptureMetadataOutput *output = [[AVCaptureMetadataOutput alloc] init];
    if ([self.session canAddOutput:output]) [self.session addOutput:output];
    [output setMetadataObjectsDelegate:self queue:dispatch_get_main_queue()];
    if ([[output availableMetadataObjectTypes] containsObject:AVMetadataObjectTypeQRCode])
        output.metadataObjectTypes = @[AVMetadataObjectTypeQRCode];
    self.preview = [AVCaptureVideoPreviewLayer layerWithSession:self.session];
    self.preview.videoGravity = AVLayerVideoGravityResizeAspectFill;
    [self.view.layer addSublayer:self.preview];

    // kılavuz kare (krem kenarlı, köşeleri yuvarlak) + başlık + Vazgeç
    self.frameView = [[UIView alloc] initWithFrame:CGRectZero];
    self.frameView.layer.borderColor = [UIColor colorWithRed:1.0 green:0.85 blue:0.35 alpha:1.0].CGColor;
    self.frameView.layer.borderWidth = 5.0;
    self.frameView.layer.cornerRadius = 22.0;
    [self.view addSubview:self.frameView];

    UILabel *title = [[UILabel alloc] initWithFrame:CGRectZero];
    title.tag = 11;
    title.text = self.titleText;
    title.textColor = [UIColor whiteColor];
    title.font = [UIFont boldSystemFontOfSize:24];
    title.textAlignment = NSTextAlignmentCenter;
    title.numberOfLines = 2;
    title.shadowColor = [UIColor colorWithWhite:0 alpha:0.6];
    title.shadowOffset = CGSizeMake(0, 2);
    [self.view addSubview:title];

    UIButton *cancel = [UIButton buttonWithType:UIButtonTypeSystem];
    cancel.tag = 12;
    [cancel setTitle:self.cancelText forState:UIControlStateNormal];
    [cancel setTitleColor:[UIColor colorWithRed:0.42 green:0.25 blue:0.06 alpha:1] forState:UIControlStateNormal];
    cancel.titleLabel.font = [UIFont boldSystemFontOfSize:22];
    cancel.backgroundColor = [UIColor colorWithRed:1.0 green:0.97 blue:0.88 alpha:1.0];
    cancel.layer.cornerRadius = 26.0;
    [cancel addTarget:self action:@selector(onCancel) forControlEvents:UIControlEventTouchUpInside];
    [self.view addSubview:cancel];
}

- (void)viewDidAppear:(BOOL)animated
{
    [super viewDidAppear:animated];
    if (self.failReason != nil) { [self finish:nil reason:self.failReason]; return; }
    if (self.finished || self.session == nil) return;
    AVAuthorizationStatus st = [AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
    if (st == AVAuthorizationStatusDenied || st == AVAuthorizationStatusRestricted) { [self finish:nil reason:@"denied"]; return; }
    AVCaptureSession *s = self.session;
    dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{ [s startRunning]; });
}

- (void)viewDidLayoutSubviews
{
    [super viewDidLayoutSubviews];
    CGRect b = self.view.bounds;
    self.preview.frame = b;
    UIInterfaceOrientation o = self.view.window.windowScene.interfaceOrientation;
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    if (self.preview.connection.isVideoOrientationSupported)
        self.preview.connection.videoOrientation = o == UIInterfaceOrientationLandscapeLeft ? AVCaptureVideoOrientationLandscapeLeft
                                                 : o == UIInterfaceOrientationLandscapeRight ? AVCaptureVideoOrientationLandscapeRight
                                                 : AVCaptureVideoOrientationPortrait;
#pragma clang diagnostic pop
    CGFloat side = MIN(b.size.width, b.size.height) * 0.56;
    self.frameView.frame = CGRectMake((b.size.width - side) / 2, (b.size.height - side) / 2 - 10, side, side);
    UIView *title = [self.view viewWithTag:11];
    title.frame = CGRectMake(40, 18, b.size.width - 80, 64);
    UIView *cancel = [self.view viewWithTag:12];
    cancel.frame = CGRectMake((b.size.width - 220) / 2, b.size.height - 70, 220, 52);
}

- (void)captureOutput:(AVCaptureOutput *)output didOutputMetadataObjects:(NSArray<__kindof AVMetadataObject *> *)objects fromConnection:(AVCaptureConnection *)connection
{
    if (self.finished) return;
    for (AVMetadataObject *o in objects)
    {
        if (![o isKindOfClass:[AVMetadataMachineReadableCodeObject class]]) continue;
        NSString *text = ((AVMetadataMachineReadableCodeObject *)o).stringValue;
        if (text.length == 0) continue;
        // Moyo'nun kartında oyunu indirme karesi de var (https://…): giriş kodu taşımayan bağlantı okumayı bitirmez
        if (self.hintText.length > 0 && [text containsString:@"://"] && ![text.lowercaseString hasPrefix:@"pofiadasi://"])
        {
            ((UILabel *)[self.view viewWithTag:11]).text = self.hintText;
            continue;
        }
        UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
        [g notificationOccurred:UINotificationFeedbackTypeSuccess];
        [self finish:text reason:nil];
        return;
    }
}

- (void)onCancel { [self finish:nil reason:@"cancel"]; }

- (void)finish:(NSString *)text reason:(NSString *)reason
{
    if (self.finished) return;
    self.finished = YES;
    AVCaptureSession *s = self.session;
    if (s != nil) dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{ [s stopRunning]; });
    NSString *recv = self.receiver;
    void (^send)(void) = ^{
        if (text != nil) UnitySendMessage([recv UTF8String], "OnQrScanned", [text UTF8String]);
        else UnitySendMessage([recv UTF8String], "OnQrCancel", [reason UTF8String]);
        gPofiQr = nil;
    };
    if (self.presentingViewController != nil) [self dismissViewControllerAnimated:YES completion:send];
    else dispatch_async(dispatch_get_main_queue(), send);
}

@end

extern "C" int PofiQrAvailable()
{
    return [AVCaptureDevice defaultDeviceWithMediaType:AVMediaTypeVideo] != nil ? 1 : 0;
}

extern "C" void PofiQrScan(const char *receiver, const char *title, const char *cancel, const char *hint)
{
    NSString *recv = [NSString stringWithUTF8String:receiver ? receiver : "PofiQr"];
    NSString *t = [NSString stringWithUTF8String:title ? title : ""];
    NSString *c = [NSString stringWithUTF8String:cancel ? cancel : "Vazgeç"];
    NSString *h = [NSString stringWithUTF8String:hint ? hint : ""];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (gPofiQr != nil) return;
        void (^open)(void) = ^{
            PofiQrController *vc = [[PofiQrController alloc] init];
            vc.receiver = recv; vc.titleText = t; vc.cancelText = c; vc.hintText = h;
            vc.modalPresentationStyle = UIModalPresentationFullScreen;
            gPofiQr = vc;
            [UnityGetGLViewController() presentViewController:vc animated:YES completion:nil];
        };
        AVAuthorizationStatus st = [AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
        if (st == AVAuthorizationStatusNotDetermined)
        {
            [AVCaptureDevice requestAccessForMediaType:AVMediaTypeVideo completionHandler:^(BOOL granted) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (granted) open();
                    else UnitySendMessage([recv UTF8String], "OnQrCancel", "denied");
                });
            }];
        }
        else if (st == AVAuthorizationStatusAuthorized) open();
        else UnitySendMessage([recv UTF8String], "OnQrCancel", "denied");
    });
}

// ---------------------------------------------------------------------------------------------------------------------
// PofiPush*: çocuğa anlık bildirim (K7 B, kullanıcı kararı 2 Kasım 2026; oyun tarafı 2 Aralık 2026). Varsayılan kapalı: yalnız
// ebeveyn Moyo'da açtıysa ve veli oyunda ebeveyn kapısının arkasında kabul ettiyse çağrılır (Core/PushBridge.cs).
//   PofiPushRequest(alıcı, ask, key): key = 0 → yalnız izin, anahtar istenmez (OnPushGranted); ask = 1 → izin sorulmadıysa iOS sorusu açılır; ask = 0 → soru açılmaz, izin varsa anahtar yenilenir.
//   Sonuç UnitySendMessage ile: <alıcı>.OnPushToken("<onaltılık cihaz anahtarı>") ya da <alıcı>.OnPushFail("denied" | "off" | "unasked" | "failed").
// Cihaz anahtarı uygulama temsilcisine gelir: UnityAppController alt sınıfı (IMPL_APP_CONTROLLER_SUBCLASS; projede başka alt sınıf yok).
// Bildirim içeriği sunucudadır (push-apns: günde en çok 1 haber + veli seçimiyle en çok 3 hatırlatma, sessiz saatler, genel metin);
// uygulama açıkken gelen bildirim gösterilmez (haber zaten oyunda görünür); dokunulan bildirimin türü PofiPushTakeTap ile alınır. Derlemede bildirim yetkisi (aps-environment) yoksa iOS "failed" döndürür: akış sessizce bekler.
#import <UserNotifications/UserNotifications.h>
#include "UnityAppController.h"

// Alıcı adı düz C dizisinde tutulur: derleme ARC'li de olsa ARC'siz de olsa güvenli (kalıcı nesne tutulmaz).
static char gPofiPushReceiver[64] = "";

static void PofiPushSend(NSString *method, NSString *arg)
{
    if (gPofiPushReceiver[0] == 0) return;
    NSString *recv = [NSString stringWithUTF8String:gPofiPushReceiver];
    if (recv == nil) return;
    NSString *value = arg != nil ? arg : @"";
    void (^send)(void) = ^{ UnitySendMessage([recv UTF8String], [method UTF8String], [value UTF8String]); };
    if ([NSThread isMainThread]) send();
    else dispatch_async(dispatch_get_main_queue(), send);
}

// Açılış verisi ve iOS yanıtı aynı dokunmayı bildirebilir. Unity hazır olana dek yalnız türü tut.
static bool gPofiReminderPending = false;
static long long gPofiLastReminderId = 0;

static void PofiRecordPushTap(NSDictionary *info)
{
    if (![info isKindOfClass:[NSDictionary class]]) return;
    NSDictionary *body = [info[@"body"] isKindOfClass:[NSDictionary class]] ? info[@"body"] : nil;
    if (![@"task_reminder" isEqual:(info[@"kind"] ?: body[@"kind"])]) return;
    id value = info[@"notification_id"] ?: body[@"notification_id"];
    long long nid = [value isKindOfClass:[NSNumber class]] ? [value longLongValue] : 0;
    @synchronized ([UNUserNotificationCenter class]) {
        if (nid > 0 && nid == gPofiLastReminderId) return;
        gPofiLastReminderId = nid;
        gPofiReminderPending = true;
    }
}

@interface PofiAppController : UnityAppController <UNUserNotificationCenterDelegate>
@end

@implementation PofiAppController

- (BOOL)application:(UIApplication *)application didFinishLaunchingWithOptions:(NSDictionary *)launchOptions
{
    // Temsilci açılışta kurulur: uygulama kapalıyken bildirime dokunulunca da yanıt buraya gelir.
    [UNUserNotificationCenter currentNotificationCenter].delegate = self;
    BOOL started = [super application:application didFinishLaunchingWithOptions:launchOptions];
    [UNUserNotificationCenter currentNotificationCenter].delegate = self;
    if (started && application.applicationState != UIApplicationStateBackground)
        PofiRecordPushTap(launchOptions[UIApplicationLaunchOptionsRemoteNotificationKey]);
    return started;
}

// Uygulama açıkken gelen bildirim gösterilmez (haber ve maceralar zaten oyunda görünür).
- (void)userNotificationCenter:(UNUserNotificationCenter *)center willPresentNotification:(UNNotification *)notification
         withCompletionHandler:(void (^)(UNNotificationPresentationOptions))completionHandler
{
    completionHandler(UNNotificationPresentationOptionNone);
}

- (void)userNotificationCenter:(UNUserNotificationCenter *)center didReceiveNotificationResponse:(UNNotificationResponse *)response
         withCompletionHandler:(void (^)(void))completionHandler
{
    if ([response.actionIdentifier isEqualToString:UNNotificationDefaultActionIdentifier])
        PofiRecordPushTap(response.notification.request.content.userInfo);
    completionHandler();
}

- (void)application:(UIApplication *)application didRegisterForRemoteNotificationsWithDeviceToken:(NSData *)deviceToken
{
    const unsigned char *bytes = (const unsigned char *)[deviceToken bytes];
    NSUInteger n = [deviceToken length];
    NSMutableString *hex = [NSMutableString stringWithCapacity:n * 2];
    for (NSUInteger i = 0; i < n; i++) [hex appendFormat:@"%02x", bytes[i]];
    PofiPushSend(@"OnPushToken", hex);
}

- (void)application:(UIApplication *)application didFailToRegisterForRemoteNotificationsWithError:(NSError *)error
{
    NSLog(@"PofiPush: cihaz anahtarı alınamadı: %@", error);
    PofiPushSend(@"OnPushFail", @"nokey");      // izin var, Apple anahtar vermedi
}

@end

IMPL_APP_CONTROLLER_SUBCLASS(PofiAppController)

extern "C" int PofiPushAvailable()
{
    return 1;
}

// Son dokunulan bildirimin türü (yoksa NULL) ve sıfırlar. Unity dönen diziyi free ile bırakır: strdup.
extern "C" char *PofiPushTakeTap()
{
    @synchronized ([UNUserNotificationCenter class]) {
        if (!gPofiReminderPending) return NULL;
        gPofiReminderPending = false;
        return strdup("task_reminder");
    }
}

extern "C" void PofiPushRequest(const char *receiver, int ask, int key)
{
    strlcpy(gPofiPushReceiver, (receiver != NULL && receiver[0] != 0) ? receiver : "PofiPush", sizeof(gPofiPushReceiver));
    BOOL mayAsk = ask != 0, wantKey = key != 0;      // anahtar yalnız ebeveyn açtıysa istenir
    UNUserNotificationCenter *center = [UNUserNotificationCenter currentNotificationCenter];
    void (^registerNow)(void) = ^{
        if (!wantKey) { PofiPushSend(@"OnPushGranted", @""); return; }
        dispatch_async(dispatch_get_main_queue(), ^{
            [[UIApplication sharedApplication] registerForRemoteNotifications];
        });
    };
    [center getNotificationSettingsWithCompletionHandler:^(UNNotificationSettings *settings) {
        UNAuthorizationStatus st = settings.authorizationStatus;
        if (st == UNAuthorizationStatusNotDetermined)
        {
            if (!mayAsk) { PofiPushSend(@"OnPushFail", @"unasked"); return; }
            [center requestAuthorizationWithOptions:(UNAuthorizationOptionAlert | UNAuthorizationOptionSound)
                                  completionHandler:^(BOOL granted, NSError *error) {
                if (granted) registerNow();
                else PofiPushSend(@"OnPushFail", @"denied");
            }];
        }
        else if (st == UNAuthorizationStatusDenied)
        {
            PofiPushSend(@"OnPushFail", mayAsk ? @"denied" : @"off");
        }
        else registerNow();   // izin verilmiş (ya da geçici izin): anahtarı al / yenile
    }];
}
