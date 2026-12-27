# AutoDev execution protocol

Only nl-desktop-cloud is writable. Read the latest branch head and queue before each unit. Inspect existing implementation and CI for that exact commit; do not repeat completed work. If CI is pending, wait or yield without writing competing changes.

Build a single atomic tree containing the implementation, tests and any truthful queue checkpoint. Create a commit with the observed head as its parent. Update the branch using expected_sha equal to that head and force=false. Never use unconditional ref updates or contents writes for agent implementation. On conflict discard the proposed ref update and re-read the head and queue; do not blindly retry. This is optimistic concurrency, not an exclusive worker lock.

On restart inspect current head, queue and matching CI results. A commit without matching successful CI is not accepted. Record offline_passed only with actual offline evidence; accepted requires real acceptance evidence as defined by the approved plan. Never infer real provider or native UI acceptance from CI. Keep blocked tasks blocked until actual dependencies are available. Limit retries of unchanged failures; stop on missing authorization or inputs. No paid services, secrets, private code, force pushes, main merges or production releases.

CI concurrency serializes runs but does not lock AI writers. Pending CI may be superseded; verify the exact SHA. The queue is a checkpoint, not an executable AI agent.
