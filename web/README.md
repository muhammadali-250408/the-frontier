# The Frontier: browser MVP

A playable, no-install browser version of The Frontier's core loop (Pacific Northwest river valley, c. 1851),
built in plain HTML, CSS and JavaScript with Three.js. It is a prototype for feel and design, separate from the Unity project.

Run it: `python3 -m http.server -d web 8000` and open http://localhost:8000 (ES modules need a web server, not `file://`).
Options: `?seed=1851&time=20&weather=rain&debug=1&quality=low|medium|high`.

How the code fits together: [CONTRACT.md](CONTRACT.md).
