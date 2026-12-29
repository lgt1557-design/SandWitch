# 그림 폴더를 영상으로 잇는다: blender -b --factory-startup -P movie.py -- 그림폴더 결과.mp4
import bpy, sys, os
d,out=map(os.path.abspath,sys.argv[sys.argv.index('--')+1:][:2]); L=sorted(f for f in os.listdir(d) if f.endswith('.jpg')); sc=bpy.context.scene; W,H=bpy.data.images.load(f'{d}/{L[0]}').size
s=sc.sequence_editor_create().strips.new_image('v',f'{d}/{L[0]}',1,1); [s.elements.append(f) for f in L[1:]]; s.frame_final_duration=len(L); sc.frame_start,sc.frame_end=1,len(L)
R=sc.render; R.fps=30; R.resolution_x,R.resolution_y=W//2*2,H//2*2; R.resolution_percentage=100; sc.view_settings.view_transform='Standard'; R.image_settings.media_type='VIDEO'; R.ffmpeg.format='MPEG4'; R.ffmpeg.codec='H264'; R.ffmpeg.constant_rate_factor='HIGH'; R.use_file_extension=False; R.filepath=out; bpy.ops.render.render(animation=True); print('RESULT 영상',len(L),W,H)
