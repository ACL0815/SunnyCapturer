# Sol review R3

codex/gpt-6.1-sol, xhigh, default. No product fixdiff findings. All16 product and24 operational hashes match the frozen inputs. Read-only source review.

One warning. Release.Binding.buildInputs excludes every directory called bin or obj recursively. The product's DefaultItemExcludes is project-relative bin/**;obj/**. The installed SDK Compile default includes **/*.cs. Therefore a nested Capture/obj/Extra.cs can be compiled without being inventoried. Existing regression coverage incorrectly expects nested Capture/obj content to be ignored.

Fix only project-root bin and obj exclusions. Add tests that nested bin/obj additions, modifications and deletions invalidate a frozen final binding. Retain actual root generated output exclusions. This is the same complete-inventory invariant after fixround2, so the fresh Sol-xhigh R3 review supplies a source-backed diagnosis and patchstop remains until isolated MSBuild/input reproduction is recorded. Root's third fixround may then apply the minimal proven correction. No speculative product changes.

Final binding and deployment remain closed. An independent verifier of this still-unfixed operational stand must not mint PASS authorization. Native validation stays pending as authorized.
