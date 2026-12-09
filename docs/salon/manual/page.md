# The page

```
/                          leads to the skin last opened in this browser, the plane at first
/plane                     salon as a plane: each repository a tree about its Desk; selecting a plan, a step or a task shows its inside alone
/list                      the same world as nested lists
/r/<key>                   one repository's list
/r/<key>/tasks/<task-id>   one task at full width
/usage                     what was spent: against each limit, by model, by repository and by day
?at=<node id>              on /plane, /list and /r/<key>: what is selected
```

- The page is in three layers. **State** is `WorldView` (`Salon.Core`), mapped from tasks.
  **Interaction** is `WorldSession` and `Salon.UI/World/`: selection, focus, keys, the
  address and the right-hand column, the same under every skin. A **skin** draws the world
  and reports what the person did: `Salon.UI/Plane/` and `World/Outline.razor`. Nothing
  outside `Plane/` may know where anything is drawn; a test scans for it.
- **The plane draws one scene at a time.** `WorldSession.Scope` is the nearest plan, plan
  step or task that holds something, at or above the selection. `PlaneLayout.Of(world,
  scope)` lays out that thing's inside within its bound, and the top where there is no
  scope. Nothing is drawn over anything else. A thing outside the scene that a line runs to
  is a proxy beside the bound (`PlaneLayout.Proxies`). On a change of scene the page writes
  `data-passage` and `plane.js` moves the view from the mark to its scene or back.
  `plans/done/plane_scenes_plan.md` and `plans/done/plane_passage_plan.md` have the rest.
- **Words on the page cost the reader.** A label is a short, usual noun phrase or verb:
  "Notes", "Add budget", "Decline". It does not explain what the thing is, whose it is or
  how it works: the reader learns that once. No sentence stands on a view to explain it.
  What needs saying goes in a tip of a few words or behind a disclosure, and a message
  the page answers with is one short sentence. Text written for an agent, such as a
  heading in its standing text, is not shown on the page.
- A new skin is a component given the world and the session, a page of its own, and one
  entry in `Skins.cs`.
- **The bar** in the header takes a message for the listener (`WorldSession.Listener`, the
  nearest thing to the selection that may be talked to) or, beginning with `/`, a command.
  What a line means is `Bar.cs`; a new command is an entry there and a case in
  `Layout/CommandBar.razor`. It is the only place a message is written: focus in it drops
  a panel with the listener's conversation and the commands that apply. `bar.js` opens
  and closes the panel; the server knows only whether it is pinned.
- **Archived tasks** are left out of `ITaskFeed.Tasks`, and so of every list, count and
  skin, and given apart in `ITaskFeed.Archived`. The machine keeps which in `archived.json`
  in its data folder (`ArchivedTasks`); nothing in a repository is written.
- **`serve --mock <scene>`** serves a made-up world from `Salon.Mock` for building the page:
  port 5141, source tree only, `SALON_HOME` needed, nothing real read or started. Scenes:
  `quiet-task`, `queue`, `review-loop`, `swarm`, `three-repositories`, `concept`, `questions`,
  `sixty-finished`, `thirty-live`, `fifty-live`, `failing-checks`, `plans`, `merge-held`, `loops`. Scenes with a Desk or a board show proposals, and say so.

The page reads a held snapshot, which the feed refreshes; a render does not read the repository. What the feed reads is kept by stamps, so a quiet refresh reads little (see "How the feed reads" in `server.md`).
