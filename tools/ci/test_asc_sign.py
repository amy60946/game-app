# asc_sign.py: yalnız bu hattın açtığı sertifikalar iptal edilir. Apple'a bağlanmaz. python3 tools/ci/test_asc_sign.py
import base64, contextlib, io, json, os, sys, tempfile, unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(__file__))
import asc_sign as a  # noqa: E402

B, NOW = 'com.ornek', 1_800_000_000
ESKI, YENI = NOW - 86400, NOW - 600


def cert(cid, icerik=b''): return {'id': cid, 'attributes': {'certificateContent': base64.b64encode(icerik or cid.encode()).decode()}}
def profil(ad, *cids): return {'attributes': {'name': ad}, 'relationships': {'certificates': {'data': [{'id': c} for c in cids]}}}


class Apple:
    """call() taklidi: sertifika sınırı dolu; silinince açılır."""

    def __init__(self, certs, profiles=(), sinir=None):
        self.certs, self.profiles, self.silinen, self.sinir = list(certs), list(profiles), [], len(certs) if sinir is None else sinir

    def __call__(self, tok, method, path, body=None, ok_missing=False):
        if method == 'DELETE':
            cid = path.rsplit('/', 1)[1]; self.silinen.append(cid); self.certs = [c for c in self.certs if c['id'] != cid]; return {}
        if method == 'POST':
            if len(self.certs) >= self.sinir: raise RuntimeError('POST /certificates → 409 maximum number of certificates')
            return {'data': cert('yeni')}
        return {'data': self.profiles if path.startswith('/profiles') else self.certs}


class Dagitim(unittest.TestCase):
    def yeni(self, apple, uyku=None):
        """Gerçekte beklemez: self.bekleme uyunan süreler, self.belirtec alınan belirteç sayısı."""
        self.bekleme, self.belirtec = [], 0
        def uyu(sn):
            self.bekleme.append(sn)
            if uyku: uyku(len(self.bekleme))
        def taze(): self.belirtec += 1; return 't%d' % self.belirtec
        with mock.patch.object(a, 'call', apple), mock.patch.object(a.time, 'time', lambda: NOW), mock.patch.object(a.time, 'sleep', uyu), \
                contextlib.redirect_stdout(io.StringIO()):
            return a.new_dist_cert(taze, {}, B)

    def test_taninmayan_silinmez_bekler_sonra_acik_hata(self):
        for profiller in ([], [profil('Elle yapılmış', 'kisi')], [profil('CI com.baska %d' % ESKI, 'kisi')],
                          [profil('CI %s %d' % (B, ESKI), 'kisi'), profil('Elle yapılmış', 'kisi')],
                          [profil('CI %s %d' % (B, YENI), 'kisi')]):   # son: süren iş
            apple = Apple([cert('kisi')], profiller)
            with self.assertRaises(SystemExit) as hata: self.yeni(apple)
            self.assertIn('::error::', str(hata.exception))
            self.assertEqual(apple.silinen, [])
            self.assertEqual(sum(self.bekleme), 25 * 60)
            self.assertTrue(all(60 <= sn <= 120 for sn in self.bekleme))

    def test_baska_derleme_bitince_devam_eder(self):
        apple = Apple([cert('kisi'), cert('baska-is')])
        def uyku(n):
            if n == 20: apple.certs = [cert('kisi')]   # öteki derleme kendi sertifikasını iptal etti
        self.assertEqual(self.yeni(apple, uyku)['data']['id'], 'yeni')
        self.assertEqual((len(self.bekleme), apple.silinen), (20, []))
        self.assertGreaterEqual(self.belirtec, 20)   # her denemede yeni belirteç (15 dakikada eskir)

    def test_beklerken_baska_hata_hemen_duser(self):
        apple = Apple([cert('kisi')])
        def bozuk(tok, method, path, body=None, ok_missing=False):
            if method == 'POST' and self.bekleme: raise RuntimeError('POST /certificates → 403')
            return apple(tok, method, path, body, ok_missing)
        with self.assertRaises(RuntimeError): self.yeni(bozuk)
        self.assertEqual((len(self.bekleme), apple.silinen), (1, []))

    def test_yalniz_kendi_kalintisi_silinir(self):
        apple = Apple([cert('kisi'), cert('bizim')], [profil('Elle', 'kisi'), profil('CI %s %d' % (B, ESKI), 'bizim')])
        self.assertEqual(self.yeni(apple)['data']['id'], 'yeni')
        self.assertEqual((apple.silinen, self.bekleme), (['bizim'], []))

    def test_sinir_dolu_degilse_hicbir_sey_silinmez(self):
        apple = Apple([cert('kisi')], sinir=2)
        self.yeni(apple)
        self.assertEqual(apple.silinen, [])

    def test_baska_hata_silme_yapmaz(self):
        with mock.patch.object(a, 'call', side_effect=RuntimeError('POST /certificates → 403')) as cagri, self.assertRaises(RuntimeError):
            a.new_dist_cert(lambda: 't', {}, B)
        self.assertEqual(cagri.call_count, 1)


class Gelistirme(unittest.TestCase):
    def temizle(self, apple, once, sonra):
        with tempfile.TemporaryDirectory() as d, mock.patch.object(a, 'call', apple), mock.patch.object(a, 'token', lambda p8: 't'), \
                contextlib.redirect_stdout(io.StringIO()):
            yol = os.path.join(d, 'once.json')
            if once is not None: open(yol, 'w').write(json.dumps([a.fingerprint(base64.b64encode(x)) for x in once]))
            with mock.patch.object(a, 'local_dev_certs', lambda: {a.fingerprint(base64.b64encode(x)) for x in sonra}):
                a.dev_cleanup('p8', yol)

    def test_yalniz_bu_iste_acilan_silinir(self):
        apple = Apple([cert('kisi'), cert('oteki-is'), cert('onceden'), cert('bu-is')])
        self.temizle(apple, [b'onceden'], [b'onceden', b'bu-is'])
        self.assertEqual(apple.silinen, ['bu-is'])

    def test_kayit_yoksa_ya_da_yenisi_yoksa_silinmez(self):
        for once in (None, [b'onceden']):
            apple = Apple([cert('onceden')])
            self.temizle(apple, once, [b'onceden'])
            self.assertEqual(apple.silinen, [])

    def test_anahtar_zinciri_okunamazsa_kayit_yazilmaz(self):
        with tempfile.TemporaryDirectory() as d, mock.patch.object(a.subprocess, 'run', side_effect=a.subprocess.CalledProcessError(1, 'security')):
            yol = os.path.join(d, 'once.json')
            with self.assertRaises(a.subprocess.CalledProcessError): a.dev_snapshot(yol)
            self.assertFalse(os.path.exists(yol))   # kayıt yoksa dev_cleanup hiçbir şey silmez


if __name__ == '__main__':
    unittest.main()
