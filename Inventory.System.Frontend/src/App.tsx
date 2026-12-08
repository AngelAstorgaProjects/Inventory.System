import { App as AntApp, ConfigProvider } from "antd";
import esES from "antd/locale/es_ES";
import { BrowserRouter } from "react-router";
import { SessionProvider } from "./features/auth/session/SessionContext";
import { InventoryApp } from "./InventoryApp";
import { theme } from "./theme";
import "./App.css";

export default function App() {
  return (
    <ConfigProvider locale={esES} theme={theme}>
      <AntApp>
        <SessionProvider>
          <BrowserRouter>
            <InventoryApp />
          </BrowserRouter>
        </SessionProvider>
      </AntApp>
    </ConfigProvider>
  );
}
