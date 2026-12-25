# App Store dağıtım imzası (elle, yerelde): API anahtarıyla geçici bir "Apple Distribution" sertifikası + IOS_APP_STORE
# profili oluşturur. Neden: Xcode'un bulut imzası App Store doğrulamasından geçmeyen imza üretti ("Invalid Signature").
# Sertifika işin sonunda iptal edilir (cleanup); yüklenmiş TestFlight/App Store derlemeleri bundan etkilenmez.
# Kullanım:
#   python3 asc_sign.py create <p8> <bundle_id> <çıkış_klasörü>   → key.pem, cert.der, profile.mobileprovision, info.json
#   python3 asc_sign.py cleanup <p8> <info.json>
#   python3 asc_sign.py dev_snapshot <dosya> / dev_cleanup <p8> <dosya>   → bu işte Xcode'un açtığı geliştirme sertifikasını iptal eder
# Kural: yalnız bu hattın açtığı bilinen sertifika iptal edilir; tanınmayana dokunulmaz (testi test_asc_sign.py).
# Ortam: ASC_KEY_ID, ASC_ISSUER_ID. Gizli bilgiler loga yazılmaz.
import base64, hashlib, json, os, re, subprocess, sys, time, urllib.error, urllib.request

API = 'https://api.appstoreconnect.apple.com/v1'

def token(p8):
    import jwt
    now = int(time.time())
    return jwt.encode({'iss': os.environ['ASC_ISSUER_ID'], 'iat': now, 'exp': now + 900, 'aud': 'appstoreconnect-v1'},
                      open(p8).read(), algorithm='ES256', headers={'kid': os.environ['ASC_KEY_ID'], 'typ': 'JWT'})

def call(tok, method, path, body=None, ok_missing=False):
    req = urllib.request.Request(API + path, method=method, data=json.dumps(body).encode() if body else None,
                                 headers={'Authorization': 'Bearer ' + tok, 'Content-Type': 'application/json'})
    try:
        with urllib.request.urlopen(req) as r:
            raw = r.read()
            return json.loads(raw) if raw else {}
    except urllib.error.HTTPError as e:
        msg = e.read().decode()[:600]
        if ok_missing and e.code == 404: return {}
        raise RuntimeError('%s %s → %d %s' % (method, path.split('?')[0], e.code, msg))

# Yarım kalmış bir işten kalan dağıtım sertifikaları. Kayıt App Store Connect'teki profildir: create() her sertifikaya
# "CI <bundle> <zaman>" adlı bir profil bağlar. Sertifika ancak bağlı olduğu BÜTÜN profiller bu uygulamanın böyle adlanmış
# profilleriyse ve en yenisi STALE saniyeden eskiyse (süren iş değilse) bizimdir.
STALE = 3 * 3600   # iş süresi sınırı en çok 150 dk

def own_leftovers(certs, profiles, bundle, now):
    linked = {}
    for p in profiles:
        for c in ((p.get('relationships') or {}).get('certificates') or {}).get('data') or []:
            linked.setdefault(c['id'], []).append(p['attributes'].get('name') or '')
    def ours(names):
        times = [re.fullmatch(r'CI %s (\d+)' % re.escape(bundle), n) for n in names]
        return bool(times) and all(times) and now - max(int(m.group(1)) for m in times) > STALE
    return [c for c in certs if ours(linked.get(c['id'], []))]

def all_profiles(tok):
    path, found = '/profiles?include=certificates&limit[certificates]=50&limit=200', []
    while path:
        r = call(tok, 'GET', path)
        found += r['data']
        path = ((r.get('links') or {}).get('next') or '').replace(API, '')
    return found

# Sınır doluysa: önce bu hattın eski kalıntısı kaldırılır; kalıntı yoksa yer büyük olasılıkla aynı hesaptaki başka bir derlemede.
# O derleme bitince kendi sertifikasını iptal eder: dakikada bir yeniden denenir, en çok 25 dakika. Beklerken hiçbir
# sertifikaya dokunulmaz (Oguz onayı, 25 Aralık 2026). fresh: yeni belirteç veren işlev (belirteç 15 dakikada eskir).
WAIT_STEP, WAIT_TRIES = 60, 25

def limit_full(e): return '409' in str(e) or 'maximum' in str(e).lower()

def new_dist_cert(fresh, body, bundle):
    def attempt():
        try:
            return call(fresh(), 'POST', '/certificates', body)
        except RuntimeError as e:
            if not limit_full(e): raise
            return None
    cert = attempt()
    if cert: return cert
    tok = fresh()
    certs = call(tok, 'GET', '/certificates?filter[certificateType]=DISTRIBUTION,IOS_DISTRIBUTION&limit=200')['data']
    own = own_leftovers(certs, all_profiles(tok), bundle, time.time())
    if own:
        for c in own: call(tok, 'DELETE', '/certificates/' + c['id'], ok_missing=True)
        print('Sertifika sınırı doluydu; bu hattın yarım kalmış işlerinden %d sertifika iptal edildi.' % len(own), flush=True)
        cert = attempt()
        if cert: return cert
    print('Dağıtım sertifikası sınırı dolu (%d sertifika). Başka bir derlemenin bitmesi bekleniyor: dakikada bir denenecek, en çok %d dakika.'
          % (len(certs), WAIT_STEP * WAIT_TRIES // 60), flush=True)
    for n in range(1, WAIT_TRIES + 1):
        time.sleep(WAIT_STEP)
        cert = attempt()
        if cert:
            print('Yer açıldı (%d. deneme).' % n, flush=True)
            return cert
    sys.exit('::error::Dağıtım sertifikası sınırı %d dakikadır dolu ve dolduranlar bu hattın yarım kalmış işinden değil; onlara '
             'dokunulmadı. Kullanılmayanı hesabın sahibi developer.apple.com › Certificates sayfasından kaldırmalı.' % (WAIT_STEP * WAIT_TRIES // 60))

def create(p8, bundle, out):
    from cryptography import x509
    from cryptography.hazmat.primitives import hashes, serialization
    from cryptography.hazmat.primitives.asymmetric import rsa
    from cryptography.x509.oid import NameOID
    os.makedirs(out, exist_ok=True)
    key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
    csr = x509.CertificateSigningRequestBuilder().subject_name(x509.Name([
        x509.NameAttribute(NameOID.COMMON_NAME, 'CI Distribution'), x509.NameAttribute(NameOID.COUNTRY_NAME, 'TR')])
    ).sign(key, hashes.SHA256())
    body = {'data': {'type': 'certificates', 'attributes': {
        'certificateType': 'DISTRIBUTION', 'csrContent': csr.public_bytes(serialization.Encoding.PEM).decode()}}}
    cert = new_dist_cert(lambda: token(p8), body, bundle)
    tok = token(p8)   # beklemede eskimiş olabilir
    cid = cert['data']['id']
    open(os.path.join(out, 'cert.der'), 'wb').write(base64.b64decode(cert['data']['attributes']['certificateContent']))
    open(os.path.join(out, 'key.pem'), 'wb').write(key.private_bytes(
        serialization.Encoding.PEM, serialization.PrivateFormat.TraditionalOpenSSL, serialization.NoEncryption()))
    os.chmod(os.path.join(out, 'key.pem'), 0o600)
    info = {'cert_id': cid}
    open(os.path.join(out, 'info.json'), 'w').write(json.dumps(info))   # profil hatasında da sertifika iptal edilebilsin
    bids = call(tok, 'GET', '/bundleIds?filter[identifier]=%s&limit=20' % bundle)['data']
    bids = [b for b in bids if b['attributes']['identifier'] == bundle]
    if not bids: raise RuntimeError('Bundle ID kayıtlı değil: ' + bundle)
    name = 'CI %s %d' % (bundle, int(time.time()))
    prof = call(tok, 'POST', '/profiles', {'data': {'type': 'profiles', 'attributes': {'name': name, 'profileType': 'IOS_APP_STORE'},
        'relationships': {'bundleId': {'data': {'type': 'bundleIds', 'id': bids[0]['id']}},
                          'certificates': {'data': [{'type': 'certificates', 'id': cid}]}}}})
    open(os.path.join(out, 'profile.mobileprovision'), 'wb').write(base64.b64decode(prof['data']['attributes']['profileContent']))
    info.update(profile_id=prof['data']['id'], profile_uuid=prof['data']['attributes']['uuid'], profile_name=name)
    open(os.path.join(out, 'info.json'), 'w').write(json.dumps(info))
    print('Dağıtım sertifikası ve App Store profili hazır:', name)

def cleanup(p8, info_path):
    if not os.path.exists(info_path): return
    info = json.load(open(info_path)); tok = token(p8)
    if info.get('profile_id'): call(tok, 'DELETE', '/profiles/' + info['profile_id'], ok_missing=True)
    if info.get('cert_id'): call(tok, 'DELETE', '/certificates/' + info['cert_id'], ok_missing=True)
    print('Geçici sertifika ve profil kaldırıldı.')

# --- Geliştirme sertifikası: Xcode otomatik imzası her işte bir tane açar. Yalnız bu işin kendi anahtar zincirine eklenmiş
# olan iptal edilir: arşivden önce zincirdeki sertifikalar yazılır (dev_snapshot), iş bitince yeni gelenler bulunur (dev_cleanup).
def local_dev_certs():
    pem = subprocess.run(['security', 'find-certificate', '-a', '-c', 'Created via API', '-p'],
                         capture_output=True, text=True, check=True).stdout   # sorgu düşerse boş liste sanılmasın: hiçbir şey iptal edilmez
    return {fingerprint(b) for b in re.findall(r'-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----', pem, re.S)}

def fingerprint(b64):
    return hashlib.sha256(base64.b64decode(b64)).hexdigest()

def dev_snapshot(path):
    certs = sorted(local_dev_certs())
    open(path, 'w').write(json.dumps(certs))

def dev_cleanup(p8, path):
    if not os.path.exists(path): return   # arşive gelinmemiş
    mine = local_dev_certs() - set(json.load(open(path)))
    if not mine: print('Bu işin açtığı geliştirme sertifikası yok.'); return
    tok = token(p8)
    certs = call(tok, 'GET', '/certificates?filter[certificateType]=DEVELOPMENT,IOS_DEVELOPMENT&limit=200')['data']
    own = [c for c in certs if c['attributes'].get('certificateContent') and fingerprint(c['attributes']['certificateContent']) in mine]
    for c in own: call(tok, 'DELETE', '/certificates/' + c['id'], ok_missing=True)
    print('Bu işin açtığı geliştirme sertifikası: %d, iptal edilen %d.' % (len(mine), len(own)))

if __name__ == '__main__':
    {'create': lambda: create(*sys.argv[2:5]), 'cleanup': lambda: cleanup(*sys.argv[2:4]),
     'dev_snapshot': lambda: dev_snapshot(sys.argv[2]), 'dev_cleanup': lambda: dev_cleanup(*sys.argv[2:4])}[sys.argv[1]]()
