# Gesture photograph credits

The gesture guide uses cropped photographic hand images from HaGRID (HAnd Gesture Recognition Image Dataset).

Creators include Alexander Kapitanov, Karina Kvanchiani, Aleksandr Nagaev, Roman Kraynov and Andrei Makhliarchuk. See the original project for the full author list and citation.

- Original project and license information https://github.com/hukenovs/hagrid
- Specific license https://github.com/hukenovs/hagrid/blob/master/license/en_us.pdf
- Dataset copy used https://huggingface.co/datasets/Jayabalambika/hagrid-classification-512p-dataset
- Paper https://arxiv.org/abs/2206.08219

The images are adapted from the training split of that copy. The hand regions were isolated, cropped, resized, and lightly adjusted for color and contrast. The adapted photographs are distributed under the HaGRID license terms linked above.

Source row indices, zero based

| Image | Row | Original label |
| --- | ---: | --- |
| pinch.png | 180002 | ok |
| up.png | 120002 | like |
| down.png | 40002 | dislike |
| fist.png | 60001 | fist |
| point.png | 210001 | one |
| palm.png | 240001 | palm |
| two.png | 460004 | two_up |

The pinch example shows thumb and index contact. Rotate, zoom, walk and navigate reuse the matching hand pose with separate movement instructions.
