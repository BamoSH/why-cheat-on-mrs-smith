# Why Cheat on Mrs Smith

**Fall 2026 · Carnegie Mellon University Entertainment Technology Center (CMU ETC) · Building Virtual Worlds (BVW) · Round 1 · Team 11**

Built in Unity for an **Adaptive Controller**. The assigned prompt was **“Procter an exam”**.

**[Download the Windows build](../../releases/latest)**

![The main menu shows Mrs Smith and her students in front of a chalkboard.](docs/images/menu.png)

## Gameplay

Two players share a classroom across two displays. One plays a student trying to cheat on a symbol exam. The other plays Mrs Smith, the teacher trying to spot the cheater.

- **Student.** Start in a randomly assigned seat. Stand to peek at the current answer, memorize the sequence of shapes, then sit to enter it. Other students stand up on their own, giving you cover.
- **Mrs Smith.** While seated, squeeze a trigger to the indicated level and release it to earn a piece of chalk. Stand to watch the classroom, then throw chalk at the left, center, or right seat. Hitting the player-controlled student deducts 10 points on the results screen.
- **Results.** The exam is submitted automatically after all 10 questions are filled in. The student wins with at least seven fully correct answers. Otherwise, Mrs Smith wins. The results screen also shows the student's score after chalk penalties.

![The student tutorial uses a chalkboard to show how to sit down and start.](docs/images/intro.png)

![Mrs Smith's view during the exam, with three possible seats to watch.](docs/images/ingame.png)

## Open in Unity

1. Clone this repository with Git LFS installed, then run `git lfs pull` in the clone to download the student model.
2. Add the cloned folder to Unity Hub and open it with Unity `6000.5.7f1`.
3. Open `Assets/Scenes/MainScene.unity` and enter Play Mode. The project uses Display 1 for the student and Display 2 for the teacher.

The Unity input bindings below describe the gamepad signals used by the Adaptive Controller setup.

| Role | Action | Gamepad binding |
| --- | --- | --- |
| Student | Hold to sit and write, release to stand and peek | Right stick click |
| Student | Enter circle, square, or triangle | X, A, or B, respectively |
| Teacher | Hold to sit and earn chalk, release to stand and watch | Left stick click |
| Teacher | Match the target level and release to earn chalk | Left or right trigger |
| Teacher | Throw chalk toward the left, center, or right seat | D-pad Left, Down, or Right, respectively |
