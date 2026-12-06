import { RouterProvider } from "@tanstack/react-router";
import { AppQueryProvider } from "./app/query-provider";
import { router } from "./app/router";
import { ChatTurnProvider } from "./features/chat-view/chat-turn-provider";

function App() {
  return (
    <AppQueryProvider>
      <ChatTurnProvider>
        <RouterProvider router={router} />
      </ChatTurnProvider>
    </AppQueryProvider>
  );
}

export default App;
