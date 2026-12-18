# 特蕾西娅动作图集

四张透明 PNG 均由内置 image_gen 生成。第一张以用户提供的头像为参考，其他三张延续第一张的角色设计。程序按行读取动作帧。前三张每行 3 格，每格 512 × 512 像素。散步图集为 1774 × 887 像素，每行 4 格，按比例计算各格起点。

| 图集 | 上排 | 下排 |
| --- | --- | --- |
| theresa.png | 待机、摸头、眨眼挥手 | 入睡、迈步 A、收步 A |
| theresa-motion.png | 闭眼、被拎起、挥手 | 醒来、迈步 B、收步 B |
| [fall.png](fall.png) | 下落、加速、摔坐 | 眩晕、揉头、起身 |
| [walk.png](walk.png) | 慢走第 1 至 4 帧 | 慢走第 5 至 8 帧 |

v1.1 起，散步使用独立的 8 帧图集。前两张中的早期步行动作已停用。

## 第一张的提示词

Use case: illustration-story. Asset type: ONE transparent PNG animation sprite atlas for a desktop companion, 3 columns by 2 rows. Wide landscape 3:2 aspect ratio, large resolution.
Image 1 is the user's character design and style reference. Draw six full-body chibi sprites of the SAME Theresa (特蕾西娅, Arknights) in this very cute polished hand-drawn anime emote style. Expand the cropped reference into a TINY round super-deformed full body, about 1.8 heads tall. Huge fluffy head, very small body and feet. Preserve the soft pale marshmallow blush-pink hair with gleaming highlights, long layered flowing locks tapering near feet, recognizable bangs, two sharp black glossy horn spires with pale reflections, black geometric diamond ornament by her temple, big luminous rose pink eyes with dark upper lashes, soft peach cheeks. Her white flared pleated dress has an asymmetric black capelet and large black high scarf collar, subtle gold diamond clasp, dark sleeves with white cuffs, little black boots. Crisp tapering deep warm charcoal ink silhouette, pastel flat cel shading with luminous soft highlights, simple readable details, adorable expressive face. All clothes and skin fully opaque.
STRICT GRID. Six equal invisible square cells on the transparent canvas. Each sprite perfectly isolated within its cell, horizontal centers at 1/6, 3/6 and 5/6, row centers at 1/4 and 3/4. Keep consistent scale, same head size, costume, horns, camera angle, proportions, hair and line art across ALL frames. Feet on same baseline within each row. Each character fills about 86% of its cell's height. Leave clear transparent margins between every sprite and around all canvas edges. No clipping, no floor, no shadow, no borders or white sticker rim, no background, no grid lines, no text, no labels, no speech balloons, no effects or detached marks.
TOP ROW, left to right:
1. Front facing standing idle, arms relaxed together in front, pretty bright rose eyes open, gentle little smile.
2. Front facing standing, EXACT delighted expression and pose from image 1, eyes squeezed shut in thick smiling crescents, tongue cutely poking out to one side and both tiny fists raised against her cheeks.
3. Same standing, one hand lifted waving hello to viewer, one eye winking with cheerful open smile.
BOTTOM ROW, left to right:
4. Sitting down asleep cradling a soft pink heart-shaped cushion, face resting against it. Eyes peacefully shut, hair pools around her. No Z's.
5. Walking cycle A. Three quarter view facing RIGHT, one boot stepping far forward towards the right, other back, opposite arms swing, eyes open. Long hair trails behind.
6. Walking cycle B. SAME orientation and head looking RIGHT as 5, legs now PASSING close together with one bent knee, opposite arm forward. These last two frames must look like an animation sequence.
Real clear alpha, no checkerboard pattern.

## 第二张的提示词

Use case: precise-object-edit. Image 1 is the edit target, a single 3x2 transparent game sprite sheet. Please make the 'next frames' version of this exact atlas. Keep the existing layout on a 1536x1024 wide TRANSPARENT canvas. Match the input drawing extremely faithfully, precise pixel registration for animation. Keep all six sprites at EXACT coordinates and size, same composition, same horns, hair, large head size, pink eyes, costume, linework and colors. Each cell is 512x512. Only these changes:
Top left: close BOTH eyes for a gentle blink. Soft curved dark eyelids. Preserve everything else exactly, especially her tiny smile, arms and pose.
Top middle: a surprised character being lifted up in the air by an invisible hand. She looks up, both wide rose pink eyes open, tiny round O mouth, arms spread straight out to her sides, legs dangling. Do not draw the hand or any props.
Top right: wave animation next frame. Keep the smiling mouth but OPEN BOTH eyes and wave her raised hand a bit higher and further out beside her head.
Bottom left: sitting in EXACT same position hugging the pink heart, slightly raise her head and open both eyes sleepily as if just waking up.
Bottom middle: continue walking RIGHT as before. Put the OTHER leg in front in a big stride towards screen right, with the nearer arm now swung forward to the RIGHT like the arm in bottom right in Image 1. Keep head and hair and face looking to the right.
Bottom right: continue walking RIGHT. feet close together in a passing step, but swing the nearer arm BACK to the left like bottom middle in Image 1. Keep head and hair and face looking to the right.
No new elements. No type, labels, grid, borders, shadows, text, floor or background. Preserve genuine alpha transparency, perfectly isolated sprites with fully opaque interiors. Keep transparent padding on all edges.

## 摔落与起身的提示词

Use case: precise-object-edit. Image 1 is the existing character and style. Please turn it into a SINGLE six-frame transparent game SPRITE ATLAS of the SAME adorable chibi Theresa accidentally dropping gently onto her bottom and getting up. Keep 3 columns, 2 rows of equal square cells with exact same position as image 1. 1536x1024 landscape. Transparent PNG. NO grid lines or labels, no text. New poses in a clear progression from midair to landing to recovery. Front view. Same cute huge head, spiky gloss black horns, little black hair diamond, fluffy blush pink long hair, expressive pink eyes, high black collar, capelet, gold diamond clasp, white pleated dress, tiny black boots, same crisp dark ink. Maintain exactly the same scale of heads in every cell. No exposed underwear, modest dress.
Top left: begins falling feet first vertically, open surprised pink eyes, tiny o mouth, arms thrown up, boots both dangling. Top middle: falling faster, squeezed shut eyes small ah mouth, long hair and scarf flying upwards, arms up, legs slightly forward. Top right: landing in a little seated plop, legs out front, squeezed shut eyes with cute > < shape, hair spread in two fans on floor, palms hit ground. Bottom left: seated on bottom, two boots in front, looking dazed with little spiral eyes, hands bracing floor, long hair settled in folds. Bottom middle: sitting, rubbing top of head with one hand, one eye open, smiling sheepishly. Bottom right: in a low crouch pushing herself upright, smiling.
All motion gentle and comical, completely unhurt. Each entire character centered individually in its cell with feet a small distance above bottom edge of that cell, same head sizes, leave clear padding around all sprites. No character touches another, no clipping. No white sticker rim, no shadows, no floor, no impact lines, no visual effects outside sprite, no extra props, no speech bubbles, no text. Transparent background, keep all costume and skin fully opaque.

## 散步的提示词

Use case: precise-object-edit. One 4x2 transparent PNG animation SPRITE SHEET. Image 1 is existing character asset. Same chibi Theresa as reference. Replace the entire layout with a perfectly regular wide 2:1 GRID OF FOUR COLUMNS AND TWO ROWS, 8 equal square cells. NO gridlines, markings or text. Each centered at 12.5%, 37.5%, 62.5%, 87.5% across and 25% and 75% down. Use maximum resolution.
Draw eight consecutive keyframes of ONE RELAXED SLOW STROLL LOOP to the RIGHT. Every single frame is three-quarter side view facing right as in the bottom right of image 1 but much slower and smaller steps, UPRIGHT, peaceful little closed smile, both rose eyes open, long pink hair falling gently, shoulders down, arms hanging almost straight down at her SIDES with a tiny natural swing by her hips. Feet nearly together, boots take small careful steps. No running, no energetic poses, never have both feet airborne, no pumping fists or leaning. Both feet stay beneath the skirt. Same head in all cells, same horizontal position and baseline. Top row frames 1-4: near leg slightly forward heel touch, down stance, passing with boots adjacent and back heel lifted, lifting other foot forward. Bottom row frames 5-8: far leg forward heel touch, down stance, opposite passing pose and near foot lifting to advance. Opposite arms and alternating legs between rows.
Maintain exactly the same adorable style and proportions, identical black diamond hairpiece, black horns, highlights, soft pink locks, charcoal mantle and high scarf, gold clasp, pleated white skirt, black ankle boots. Crisp dark outlines. Delicate cel shading. Full body. No clipping. Feet on same baseline, same scale 90% of each cell height. Even transparent padding around each sprite. Isolated on real transparency, opaque costume, no floor, shadow, sparkles, words, background, stickers or white edges.
