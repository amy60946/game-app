#!/bin/bash
# macOS + Xcode: Unity olmadan gerçek köprünün dokunma kodunu çalıştır.
set -eu
cd "$(dirname "$0")/../.."
src=Assets/_Pofi/Plugins/iOS/PofiNative.mm
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
{
  echo '#import <UserNotifications/UserNotifications.h>'
  sed -n '/^static bool gPofiReminderPending/,/^}$/p; /^extern "C" char \*PofiPushTakeTap/,/^}$/p' "$src"
  cat <<'TEST'
int main() {
    @autoreleasepool {
        assert(!PofiPushTakeTap());
        PofiRecordPushTap(nil);
        PofiRecordPushTap(@{@"kind": @"news"});
        assert(!PofiPushTakeTap());
        NSDictionary *tap = @{@"kind": @"task_reminder", @"notification_id": @33};
        PofiRecordPushTap(tap);
        PofiRecordPushTap(@{@"kind": @"news"});
        char *first = PofiPushTakeTap();
        assert(first && !strcmp(first, "task_reminder"));
        free(first);
        PofiRecordPushTap(tap);
        assert(!PofiPushTakeTap());
        PofiRecordPushTap(@{@"body": @{@"kind": @"task_reminder", @"notification_id": @34}});
        char *second = PofiPushTakeTap();
        assert(second && !strcmp(second, "task_reminder"));
        free(second);
        assert(!PofiPushTakeTap());
    }
}
TEST
} > "$tmp/test.mm"
clang++ -include cassert -include cstring -framework Foundation -framework UserNotifications "$tmp/test.mm" -o "$tmp/test"
"$tmp/test"
