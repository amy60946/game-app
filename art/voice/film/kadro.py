# seçilen sesler: {kimlik: (kim, örneğin metni)}
import json,os
K={v['ses']:(v['kim'],v['metin']) for v in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'sesler_ref.json'))).values()}
