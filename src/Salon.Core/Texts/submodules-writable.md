A submodule is a folder that contains another repository. A library is a submodule that this task can change.

Change a library's files as you change other files, within the paths that this task can write. Salon commits those files to the library and then moves the library's pointer. A submodule inside a library is read-only.

Create, change, move or delete nothing in a read-only submodule. Salon loses such a change without a message. Such a submodule is changed in its own repository. {{pointer}}

- Libraries that this task can change: {{writable}}
- Paths of the libraries that you must never change: {{protected}}
- Read-only submodules: {{all}}
- Empty submodules, whose files are not in your worktree: {{empty}}
