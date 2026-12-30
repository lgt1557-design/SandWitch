# 게임의 FBX(바이너리)에서 삼각형을 꺼낸다. 시안 페이지가 WebGL로 그릴 때 쓴다. Unity 좌표(m)로 돌려준다.
# read_fbx(파일) -> ({name, mat, v=>[[x,y,z,nx,ny,nz,u,v] x 3 ...]}, ...)
use strict; use Compress::Zlib;
my $B;
sub node { my($p)=@_; my($end,$n,$len,$nl)=unpack('VVVC',substr($B,$p,13)); return if !$end; my $name=substr($B,$p+13,$nl); $p+=13+$nl; my $stop=$p+$len; my @v;
  for(1..$n){ my $t=substr($B,$p++,1);
    if($t eq 'Y'){push @v,unpack('s<',substr($B,$p,2));$p+=2}elsif($t eq 'C'){push @v,ord substr($B,$p,1);$p++}elsif($t eq 'I'){push @v,unpack('l<',substr($B,$p,4));$p+=4}
    elsif($t eq 'F'){push @v,unpack('f<',substr($B,$p,4));$p+=4}elsif($t eq 'D'){push @v,unpack('d<',substr($B,$p,8));$p+=8}elsif($t eq 'L'){push @v,unpack('q<',substr($B,$p,8));$p+=8}
    elsif($t eq 'S'||$t eq 'R'){my $l=unpack('V',substr($B,$p,4));push @v,substr($B,$p+4,$l);$p+=4+$l}
    else{my($c,$enc,$l)=unpack('VVV',substr($B,$p,12));my $d=substr($B,$p+12,$l);$p+=12+$l;$d=uncompress($d) if $enc;push @v,[unpack({f=>'f<*',d=>'d<*',l=>'q<*',i=>'l<*',b=>'C*'}->{$t},$d)]}}
  my @k; $p=$stop; while($p<$end){my($k,$q)=node($p);last if !$k;push @k,$k;$p=$q} return({n=>$name,v=>\@v,k=>\@k},$end) }
sub kid { my($n,$name)=@_; for(@{$n->{k}}){return $_ if $_->{n} eq $name} undef }
sub mul { my($a,$b)=@_; my @r; for my $i(0..3){for my $j(0..3){$r[$i][$j]=0;$r[$i][$j]+=$a->[$i][$_]*$b->[$_][$j] for 0..3}} \@r }
sub local_m { my($m)=@_; my %p=('Lcl Translation'=>[0,0,0],'Lcl Rotation'=>[0,0,0],'Lcl Scaling'=>[1,1,1]);
  if(my $q=kid($m,'Properties70')){for(@{$q->{k}}){$p{$_->{v}[0]}=[@{$_->{v}}[4..6]] if exists $p{$_->{v}[0]}}}
  my $T=[[1,0,0,$p{'Lcl Translation'}[0]],[0,1,0,$p{'Lcl Translation'}[1]],[0,0,1,$p{'Lcl Translation'}[2]],[0,0,0,1]]; my($x,$y,$z)=map{$_*atan2(1,1)/45}@{$p{'Lcl Rotation'}}; my @s=@{$p{'Lcl Scaling'}};
  my $X=[[1,0,0,0],[0,cos $x,-sin $x,0],[0,sin $x,cos $x,0],[0,0,0,1]]; my $Y=[[cos $y,0,sin $y,0],[0,1,0,0],[-sin $y,0,cos $y,0],[0,0,0,1]]; my $Z=[[cos $z,-sin $z,0,0],[sin $z,cos $z,0,0],[0,0,1,0],[0,0,0,1]];
  mul($T,mul($Z,mul($Y,mul($X,[[$s[0],0,0,0],[0,$s[1],0,0],[0,0,$s[2],0],[0,0,0,1]])))) }
sub read_fbx { my($file)=@_; open(my $f,'<:raw',$file) or die "$file: $!"; { local $/; $B=<$f> } die "LFS 포인터라 먼저 git lfs pull: $file" if $B=~/^version https/;
  my $p=27; my %top; while(1){my($n,$q)=node($p); last if !$n; $top{$n->{n}}=$n; $p=$q}
  my(%o,%up,%mats); $o{$_->{v}[0]}=$_ for @{$top{Objects}{k}};
  for(@{$top{Connections}{k}}){my($t,$c,$d)=@{$_->{v}}; next if $t ne 'OO'; if($o{$c}&&$o{$c}{n} eq 'Material'){push @{$mats{$d}},$c}else{$up{$c}=$d}}
  my $unit=1; for(@{(kid($top{GlobalSettings},'Properties70')||{k=>[]})->{k}}){$unit=$_->{v}[4] if $_->{v}[0] eq 'UnitScaleFactor'}
  my @out; for my $g(grep{$_->{n} eq 'Geometry'}values %o){ my $mid=$up{$g->{v}[0]}; my $m=$o{$mid} or next; my $M=local_m($m); my $u=$up{$mid}; while($u&&$o{$u}){$M=mul(local_m($o{$u}),$M);$u=$up{$u}}
    my @V=@{kid($g,'Vertices')->{v}[0]}; my @I=@{kid($g,'PolygonVertexIndex')->{v}[0]}; my $uv=kid($g,'LayerElementUV'); my($U,$UI)=$uv?(kid($uv,'UV')->{v}[0],(kid($uv,'UVIndex')||{v=>[undef]})->{v}[0]):(); my $lm=kid($g,'LayerElementMaterial'); my @L=$lm?@{kid($lm,'Materials')->{v}[0]}:(0);
    (my $name=$m->{v}[1])=~s/\0.*//s; my @mn=map{(my $x=$o{$_}{v}[1])=~s/\0.*//s;$x}@{$mats{$mid}||[]}; my %part; my($poly,@c)=(0); my $k=$unit/100;
    my $P=sub{my @q=@V[$_[0]*3..$_[0]*3+2]; my @r=map{my $i=$_;$M->[$i][0]*$q[0]+$M->[$i][1]*$q[1]+$M->[$i][2]*$q[2]+$M->[$i][3]}0..2; (-$r[0]*$k,$r[1]*$k,$r[2]*$k)};
    for my $i(0..$#I){ my $x=$I[$i]; my $end=$x<0; $x=-$x-1 if $end; my $t=$U?($UI?$UI->[$i]:$i):0; push @c,[$P->($x),$U?($U->[$t*2],$U->[$t*2+1]):(0,0)]; next if !$end;
      my $mt=$mn[@L>1?$L[$poly]:$L[0]]//$name; for my $j(2..$#c){ my @t=@c[0,$j,$j-1]; my @a=map{$t[1][$_]-$t[0][$_]}0..2; my @b=map{$t[2][$_]-$t[0][$_]}0..2; my @n=($a[1]*$b[2]-$a[2]*$b[1],$a[2]*$b[0]-$a[0]*$b[2],$a[0]*$b[1]-$a[1]*$b[0]); my $l=sqrt($n[0]**2+$n[1]**2+$n[2]**2)||1; @n=map{$_/$l}@n;
        push @{$part{$mt}},map{[@$_[0..2],@n,@$_[3,4]]}@t } $poly++; @c=() }
    push @out,{name=>$name,mat=>$_,v=>$part{$_}} for sort keys %part }
  @out }
1;
