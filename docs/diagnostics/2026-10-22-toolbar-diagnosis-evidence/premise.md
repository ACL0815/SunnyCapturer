# Premise under test

The failed attempts assumed that full scene rendering or visual-tree enumeration dominates reference callbacks, so splitting RTBs and pruning traversal would make site selection cheap enough to repeat for every build and appearance recheck.

The discriminating observations are the costs of enumeration without transforms, retained buttons with the original transforms, individual transforms across the glass panel, transforms stopping below that panel, and one shared panel-to-toolbar transform. Every variant must preserve the original button candidates and patch rectangles. Whole callbacks must include state and key checks, setup, rendering, assembly and the appearance comparison.

This is diagnostic ladder stage 1 on fresh Sol xhigh. The patch stop remains active. Review-fix round 1 of 3 is unchanged. The test-only alternative is an instrument for proving cause. It does not authorize product changes or count as a fix round.
