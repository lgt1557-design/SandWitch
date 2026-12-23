# 블로그 글(.md)을 네이버 블로그에 서식째 붙여넣을 수 있는 복사용 페이지(.html)로 바꾼다. 같은 폴더에 같은 이름으로 저장한다.
# 쓰기: perl .claude/skills/blog/naver.pl Docs/개발블로그/YYYY-MM-DD.md
# 네이버 편집기가 목록·인용 태그를 바꿀 수 있어, 제목은 글자 크기와 굵기로, 목록은 • 글자로 만든다.
use strict; use warnings; use utf8;
my $path = shift or die "글 파일(.md)을 적어 주세요\n";
open my $in, '<:encoding(UTF-8)', $path or die "못 읽음: $path\n";
my $md = do { local $/; <$in> }; close $in;
$md =~ s/\r//g;
$md =~ s/^\x{FEFF}//;
$md =~ s/<!--.*?-->//gs;   # 사진 메모는 올리지 않는다

sub inline {
    my $t = shift;
    $t =~ s/&/&amp;/g; $t =~ s/</&lt;/g; $t =~ s/>/&gt;/g;
    $t =~ s/`([^`]+)`/<b>$1<\/b>/g;
    $t =~ s/\*\*(.+?)\*\*/<b>$1<\/b>/g;
    $t =~ s/\[([^\]]+)\]\(([^)]+)\)/<a href="$2">$1<\/a>/g;
    return $t;
}
sub p { my ($size, $html, $more) = @_; return qq{<p style="margin:0"><span style="font-size:${size}px;} . ($more // '') . qq{">$html</span></p>\n} }

my ($title, $body, $blank) = ('', '', 1);
my $gap = qq{<p style="margin:0"><br></p>\n};
for my $line (split /\n/, $md) {
    if ($line =~ /^\s*$/) { $body .= $gap unless $blank; $blank = 1; next }
    if ($line =~ /^# (.+)/ && !length $title) { $title = $1; next }
    if ($line =~ /^(#+) (.+)/) {
        my $size = { 1 => 28, 2 => 24, 3 => 19 }->{ length $1 } // 16;
        $body .= $gap if $size == 24 && length $body;
        $body .= p($size, '<b>' . inline($2) . '</b>');
    }
    elsif ($line =~ /^> ?(.*)/)       { $body .= p(16, '“' . inline($1) . '”', 'color:#777777;') }
    elsif ($line =~ /^(\s*)[-*] (.+)/) { $body .= p(16, (length $1 ? '&nbsp;&nbsp;&nbsp;&nbsp;- ' : '• ') . inline($2)) }
    else                              { $body .= p(16, inline($line)) }
    $blank = 0;
}
$title = inline($title);
(my $out = $path) =~ s/\.md$/.html/ or die ".md 파일이 아님\n";
open my $o, '>:encoding(UTF-8)', $out or die "못 씀: $out\n";
print $o <<"HTML";
<!DOCTYPE html>
<html lang="ko"><head><meta charset="utf-8"><title>네이버 블로그 복사용</title>
<style>
body{margin:0;background:#f3f3f3;font-family:"Malgun Gothic",sans-serif}
.bar{position:sticky;top:0;background:#fff;border-bottom:1px solid #ccc;padding:12px;text-align:center}
.bar button{font-size:16px;padding:10px 18px;margin:0 4px;cursor:pointer}
.paper{background:#fff;max-width:760px;margin:20px auto;padding:32px;line-height:1.8;color:#222}
</style></head><body>
<div class="bar"><button onclick="copy('title',this)">1. 제목 복사</button><button onclick="copy('body',this)">2. 본문 복사</button></div>
<div class="paper"><div id="title" style="font-size:28px">$title</div></div>
<div class="paper"><div id="body">
$body</div></div>
<script>
function copy(id, button) {
  const range = document.createRange(), picked = getSelection(), label = button.textContent;
  range.selectNodeContents(document.getElementById(id));
  picked.removeAllRanges(); picked.addRange(range);
  button.textContent = document.execCommand('copy') ? '복사했어요. Ctrl+V로 붙여넣으세요' : '안 됐어요. Ctrl+C를 눌러 주세요';
  setTimeout(() => button.textContent = label, 2500);
}
</script></body></html>
HTML
print "ok\n";
