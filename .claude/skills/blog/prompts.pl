use utf8;
# 하루 동안 이 프로젝트의 모든 대화에서 사용자가 직접 친 글, 질문에 고른 답, 차례마다의 마무리 요약을 시간순으로 뽑는다.
# 쓰기: 프로젝트 폴더에서  perl .claude/skills/blog/prompts.pl [YYYY-MM-DD]   (날짜를 비우면 오늘)
use strict; use warnings; use JSON::PP; use POSIX qw(strftime); use Time::Local qw(timegm);
binmode STDOUT, ':encoding(UTF-8)';

my $day = shift // strftime('%Y-%m-%d', localtime);
die "날짜는 YYYY-MM-DD 로\n" unless $day =~ /^\d{4}-\d\d-\d\d$/;
my $here = `cygpath -w "\$PWD"`; $here =~ s/\s+$//;
(my $name = $here) =~ s/[^A-Za-z0-9]/-/g;
my $dir = ($ENV{USERPROFILE} // $ENV{HOME}) . "/.claude/projects/$name"; $dir =~ s{\\}{/}g;
opendir my $dh, $dir or die "대화 기록 폴더가 없다: $dir\n";
my @files = map { "$dir/$_" } grep { /\.jsonl$/ } readdir $dh;

sub local_time {
    my ($y, $mo, $d, $h, $mi, $s) = (shift // '') =~ /^(\d+)-(\d+)-(\d+)T(\d+):(\d+):(\d+)/ or return;
    return localtime timegm($s, $mi, $h, $d, $mo - 1, $y);
}
sub text_of {
    my $c = shift;
    return $c unless ref $c;
    return join "\n", map { $_->{type} eq 'text' ? $_->{text} : $_->{type} eq 'image' ? '[그림 첨부]' : () } @$c;
}
# 블로그는 공개 글이다. 키와 메일 주소는 여기서부터 가린다.
sub clean {
    my $t = shift // '';
    $t =~ s{<command-message>.*?</command-message>\s*}{}gs;
    $t =~ s{</?command-(?:name|args)>}{}g;
    $t =~ s{<system-reminder>.*?</system-reminder>}{}gs;
    $t =~ s{[\w.+-]+\@[\w-]+\.[\w.]+}{[메일 가림]}g;
    $t =~ s{\b(?:sk|pk|ghp|gho|github_pat|AIza|AKIA|xox[bp])[-_A-Za-z0-9]{12,}}{[키 가림]}g;
    $t =~ s/^\s+|\s+$//g;
    return length $t > 3000 ? substr($t, 0, 3000) . ' …(줄임)' : $t;
}

my (@out, %seen);
for my $file (@files) {
    next if strftime('%Y-%m-%d', localtime((stat $file)[9])) lt $day;
    my ($id) = $file =~ m{([^/]{8})[^/]*$};
    open my $in, '<:raw', $file or next;
    while (my $line = <$in>) {
        next unless $line =~ /"kind":"human"/ || $line =~ /ccd_turn__wrap_up/ || $line =~ /"answers":/;
        my $e = eval { decode_json($line) } or next;
        next if $e->{isSidechain} || $seen{ $e->{uuid} // '' }++;
        my @t = local_time($e->{timestamp}) or next;
        next unless strftime('%Y-%m-%d', @t) eq $day;
        my $when = strftime('%H:%M:%S', @t);
        my $content = ref $e->{message} eq 'HASH' ? $e->{message}{content} : undef;
        if (($e->{type} // '') eq 'user') {
            if (ref $e->{origin} eq 'HASH' && ($e->{origin}{kind} // '') eq 'human') {
                my $t = clean(text_of($content));
                push @out, [$when, $id, '프롬프트', $t] if length $t;
            } elsif (ref $e->{toolUseResult} eq 'HASH' && ref $e->{toolUseResult}{answers} eq 'HASH') {
                my $a = $e->{toolUseResult}{answers};
                push @out, [$when, $id, '질문의 답', clean(join "\n", map { "$_ → " . (ref $a->{$_} ? encode_json($a->{$_}) : $a->{$_}) } grep { ref $a->{$_} || $a->{$_} !~ m{^\[User did not answer} } sort keys %$a)];
            }
        } elsif (($e->{type} // '') eq 'assistant' && ref $content eq 'ARRAY') {
            for my $c (@$content) {
                next unless ($c->{type} // '') eq 'tool_use' && ($c->{name} // '') =~ /wrap_up$/;
                push @out, [$when, $id, '마무리 요약', clean($c->{input}{recap})];
            }
        }
    }
}
@out = grep { length $_->[3] } @out;   # 답하지 않은 질문
my %sessions = map { $_->[1] => 1 } @out;
printf "# %s: 대화 %d개, 프롬프트 %d개\n", $day, scalar keys %sessions, scalar grep { $_->[2] eq '프롬프트' } @out;
printf "\n[%s · 대화 %s] %s\n%s\n", @$_ for sort { $a->[0] cmp $b->[0] } @out;
