# 特蕾西娅动作图集

两张透明 PNG 均由内置 image_gen 生成。第一张以用户提供的头像为参考，第二张在第一张的基础上补足动作。每格为 512 × 512 像素，程序按行读取。

| 图集 | 上排 | 下排 |
| --- | --- | --- |
| theresa.png | 待机、摸头、眨眼挥手 | 入睡、迈步 A、收步 A |
| theresa-motion.png | 闭眼、被拎起、挥手 | 醒来、迈步 B、收步 B |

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
