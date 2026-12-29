# 쿼터뷰 가게의 시안을 만든다. (저장소 맨 위에서 Git Bash로: perl Docs/UI/만들기/쿼터뷰가게_build.pl)
use strict; use MIME::Base64;
sub raw { open(my $f,'<:raw',$_[0]) or die "$_[0]: $!"; local $/; <$f> }
sub b { encode_base64(raw($_[0]),'') }
my $D='Docs/UI/만들기/'; my $T=raw($D.'쿼터뷰가게_tpl.html');
my %V=(FONT=>b('Assets/_Project/Art/Fonts/Jua-Regular.ttf'),BG=>b($D.'정산_배경.jpg'),SHOPA=>b($D.'쿼터뷰가게_배경1.jpg'),SHOPB=>b($D.'쿼터뷰가게_배경2.jpg'));
$T=~s/%%([A-Z]+)%%/exists $V{$1}?$V{$1}:die "없는 자리: $1"/ge;
open(my $o,'>:raw','Docs/UI/쿼터뷰가게_시안.html') or die; print $o $T; close $o; printf "%d KB\n",length($T)/1024;
