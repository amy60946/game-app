# film metni dosyası → harness komutu ( ; → § )
import sys
t=open(sys.argv[1],encoding='utf-8').read().strip().replace('\n','\\n').replace(';','§'); print('dbg story filmtext '+t,end='')
