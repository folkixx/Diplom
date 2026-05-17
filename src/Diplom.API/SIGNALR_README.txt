SignalR — realtime-события по проекту
======================================

URL хаба: /hubs/project
Авторизация: JWT. При подключении по WebSocket токен передаётся в query string: ?access_token=<access_token>

Подключение (клиент)
--------------------
1. Подключиться к хабу с токеном в URL.
2. Вызвать метод JoinProject(projectId) — подписка на события проекта (только для участников).
3. Слушать события: TaskCreated, TaskMoved, CommentAdded.

События (имена методов на клиенте)
----------------------------------
- TaskCreated   — аргумент: TaskDto (создана новая задача).
- TaskMoved     — аргумент: TaskDto (задача перемещена в другую колонку/позицию).
- CommentAdded  — аргументы: (int taskId, TaskCommentDto comment) (добавлен комментарий).
- Notification  — аргумент: NotificationDto (личное уведомление: назначение исполнителем или смена статуса задачи).

Отписка: LeaveProject(projectId).

Пример (JavaScript с @microsoft/signalr)
---------------------------------------
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/hubs/project", { accessTokenFactory: () => yourAccessToken })
  .withAutomaticReconnect()
  .build();
await connection.start();
await connection.invoke("JoinProject", projectId);
connection.on("TaskCreated", (task) => { ... });
connection.on("TaskMoved", (task) => { ... });
connection.on("CommentAdded", (taskId, comment) => { ... });
