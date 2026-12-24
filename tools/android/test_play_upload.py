"""play_upload.py kuralları, Google'a bağlanmadan: python3 tools/android/test_play_upload.py"""
import contextlib
import io
import os
import socket
import sys
import unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(__file__))
import play_upload as p  # noqa: E402

TASLAK = "HttpError 400: Only releases with status draft may be created on draft app."


class Play:
    """edits() taklidi: çağrıları yazar, istenen commit hatalarını sırayla verir."""

    def __init__(self, tracks=("production", "beta", "alpha", "internal"), commit_errors=()):
        self.names, self.errors, self.calls, self.retries = tracks, list(commit_errors), [], {}

    def _r(self, name, value=None, **kw):
        def execute(num_retries=0):
            self.calls.append((name, kw))
            self.retries[name] = num_retries
            if name == "commit" and self.errors:
                raise RuntimeError(self.errors.pop(0))
            return value
        return mock.Mock(execute=execute)

    def insert(self, **kw): return self._r("insert", {"id": "e1"}, **kw)
    def commit(self, **kw): return self._r("commit", {}, **kw)
    def delete(self, **kw): return self._r("delete", {}, **kw)
    def bundles(self): return mock.Mock(upload=lambda **kw: self._r("bundle", {"versionCode": 131}, **kw))
    def tracks(self):
        return mock.Mock(list=lambda **kw: self._r("list", {"tracks": [{"track": t} for t in self.names]}, **kw),
                         update=lambda **kw: self._r("update", {}, **kw))

    def did(self, name): return [kw for n, kw in self.calls if n == name]
    def statuses(self): return [c["body"]["releases"][0]["status"] for c in self.did("update")]


def yukle(play): return p.upload(play, "com.ornek", "a.aab", lambda path: path)


class Kurallar(unittest.TestCase):
    def test_dahili_teste_tamamlanmis_yuklenir(self):
        play = Play()
        self.assertEqual(yukle(play), ("internal", 131, "completed"))
        self.assertEqual(play.statuses(), ["completed"])
        self.assertEqual(play.did("update")[0]["track"], "internal")
        self.assertEqual(play.did("commit")[0]["changesInReviewBehavior"], "ERROR_IF_IN_REVIEW")
        self.assertEqual(play.did("delete"), [])
        self.assertEqual((play.retries["bundle"], play.retries["commit"]), (3, 0))   # yalnız dosya yeniden denenir

    def test_surum_adi_yalniz_verilince_yazilir(self):
        play = Play()
        p.upload(play, "com.ornek", "a.aab", lambda path: path, "Mağaza sürümü 131")
        self.assertEqual(play.did("update")[0]["body"]["releases"][0]["name"], "Mağaza sürümü 131")
        play = Play(); yukle(play)
        self.assertNotIn("name", play.did("update")[0]["body"]["releases"][0])

    def test_kanal_adi_qa_ise_o_kullanilir(self):
        self.assertEqual(yukle(Play(tracks=("production", "qa")))[0], "qa")

    def test_dahili_kanal_yoksa_yuklemeden_durur(self):
        play = Play(tracks=("production", "beta"))
        with self.assertRaises(p.Dur): yukle(play)
        self.assertEqual((play.did("bundle"), len(play.did("delete"))), ([], 1))

    def test_taslak_uygulamada_taslaga_duser(self):
        play = Play(commit_errors=[TASLAK])
        self.assertEqual(yukle(play)[2], "draft")
        self.assertEqual(play.statuses(), ["completed", "draft"])

    def test_baska_hatada_taslaga_dusmez_ve_duzenleme_silinir(self):
        play = Play(commit_errors=["HttpError 403: The caller does not have permission"])
        with self.assertRaises(RuntimeError): yukle(play)
        self.assertEqual((play.statuses(), len(play.did("delete"))), (["completed"], 1))

    def calistir(self, *args, jeton="t", **patches):
        out = io.StringIO()
        with contextlib.redirect_stdout(out), mock.patch.multiple(p, **patches), \
                mock.patch.dict(os.environ, {"PLAY_ACCESS_TOKEN": jeton}):
            code = p.main(list(args))
        return code, out.getvalue()

    def test_baska_kanal_reddedilir(self):
        for kanal in ("production", "beta", "alpha", "wear:qa", "Internal", ""):
            baglan = mock.Mock()
            code, out = self.calistir("com.ornek", __file__, kanal, connect=baglan)
            self.assertEqual(code, 1, kanal)
            self.assertIn("::error::", out)
            baglan.assert_not_called()

    def test_taslak_uyarisi_ve_basari_bildirimi(self):
        for errors, beklenen in (([TASLAK], "::warning::"), ([], "::notice::")):
            code, out = self.calistir("com.ornek", __file__, connect=lambda token: (Play(commit_errors=errors), str))
            self.assertEqual(code, 0)
            self.assertTrue(out.startswith(beklenen), out)

    def google(self):
        try:
            import googleapiclient  # noqa: F401
        except ImportError:
            self.skipTest("google paketleri kurulu değil")

    def test_google_paketi_kullanilan_cagrilari_tanir(self):
        self.google()
        self.addCleanup(socket.setdefaulttimeout, socket.getdefaulttimeout())
        edits, _ = p.connect("jeton")
        self.assertEqual(edits._http.http.timeout, 600)   # büyük AAB: 60 saniye yetmiyor
        uri = edits.commit(packageName="com.ornek", editId="e1", changesInReviewBehavior="ERROR_IF_IN_REVIEW").uri
        self.assertIn("changesInReviewBehavior=ERROR_IF_IN_REVIEW", uri)
        edits.tracks().list(packageName="com.ornek", editId="e1")
        edits.delete(packageName="com.ornek", editId="e1")

    def test_jeton_yoksa_baglanmadan_durur(self):
        baglan = mock.Mock()
        code, out = self.calistir("com.ornek", __file__, jeton="", connect=baglan)
        self.assertEqual(code, 1)
        self.assertIn("PLAY_ACCESS_TOKEN", out)
        baglan.assert_not_called()

    def test_jeton_loga_yazilmaz(self):
        play = Play(commit_errors=["401 Bearer GIZLI-JETON reddedildi"])
        code, out = self.calistir("com.ornek", __file__, jeton="GIZLI-JETON", connect=lambda token: (play, str))
        self.assertEqual(code, 1)
        self.assertNotIn("GIZLI", out)


if __name__ == "__main__":
    unittest.main()
