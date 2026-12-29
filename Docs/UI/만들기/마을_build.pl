# 마을의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/마을_build.pl)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; <$f> }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $T=raw($D.'마을_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),PHA=>b($D.'마을_사진_광장.jpg'),PHB=>b($D.'마을_사진_가게앞.jpg'),PHC=>b($D.'마을_사진_숲.jpg'),PHD=>b($D.'쿼터뷰가게_배경1.jpg'),SALLY=>b($D.'마을_얼굴_샐리.jpg'),EMMA=>b($D.'마을_얼굴_엠마.jpg'));
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/마을_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
