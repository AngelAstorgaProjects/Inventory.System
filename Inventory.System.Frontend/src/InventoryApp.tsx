import { useState } from "react";
import { Alert, App, Avatar, Button, Drawer, Dropdown, Menu } from "antd";
import {
  Link,
  Navigate,
  Route,
  Routes,
  useLocation,
  useNavigate,
} from "react-router";
import { RequireAuth } from "./features/auth/session/RequireAuth";
import { useIsAdmin, useSession } from "./features/auth/session/useSession";
import { disablePushNotifications, enablePushNotifications, pushSupported } from "./features/notifications/pushNotifications";
import {
  AppstoreOutlined,
  BarChartOutlined,
  BarcodeOutlined,
  HomeOutlined,
  MenuOutlined,
  ShoppingCartOutlined,
  SwapOutlined,
  TeamOutlined,
  WalletOutlined,
  WarningOutlined,
} from "@ant-design/icons";
import { useInventory } from "./data/useInventory";
import { LoginPage } from "./features/auth/login/LoginPage";
import { ProductsPage } from "./features/products/list/ProductsPage";
import { DashboardPage } from "./features/dashboard/DashboardPage";
import { SalesPage } from "./features/sales/SalesPage";
import { CashPage } from "./features/cash/CashPage";
import { MovementsPage } from "./features/movements/list/MovementsPage";
import { DiscrepanciesPage } from "./features/discrepancies/DiscrepanciesPage";
import { ReportsPage } from "./features/reports/ReportsPage";
import { UsersPage } from "./features/users/list/UsersPage";

const modules = [
  { key: "inicio", label: "Inicio", icon: <HomeOutlined /> },
  { key: "productos", label: "Productos", icon: <AppstoreOutlined /> },
  { key: "ventas", label: "Ventas", icon: <ShoppingCartOutlined /> },
  { key: "caja", label: "Caja", icon: <WalletOutlined /> },
  { key: "movimientos", label: "Movimientos", icon: <SwapOutlined /> },
  { key: "discrepancias", label: "Discrepancias", icon: <WarningOutlined /> },
  { key: "reportes", label: "Reportes", icon: <BarChartOutlined /> },
  { key: "usuarios", label: "Usuarios y roles", icon: <TeamOutlined /> },
];
export function InventoryApp() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route path="*" element={<Workspace />} />
      </Route>
    </Routes>
  );
}

function Workspace() {
  const { user, logout } = useSession();
  const isAdmin = useIsAdmin();
  // RequireAuth only renders this with a user.
  const store = useInventory(user!);
  const { message } = App.useApp();
  const route = useLocation().pathname.slice(1);
  const go = useNavigate();
  const [navigationOpen, setNavigationOpen] = useState(false);
  function navigate(key: string) {
    void go(`/${key}`);
    setNavigationOpen(false);
    window.scrollTo({ top: 0 });
  }
  // Only hides the modules; the API answers 403 to a clerk
  const adminOnly = ["usuarios", "movimientos"];
  const available = modules.filter(
    (module) => !adminOnly.includes(module.key) || store.isAdmin,
  );
  const activeRoute = available.some((module) => module.key === route)
    ? route
    : "inicio";
  const menu = (
    <Menu
      className="navigation-menu"
      mode="inline"
      selectedKeys={[activeRoute]}
      items={available}
      onClick={({ key }: { key: string }) => navigate(key)}
    />
  );

  // Same content in the desktop sidebar and the mobile drawer
  const sidebarBody = (
    <>
      <div className="sidebar-caption">MI NEGOCIO</div>
      {menu}
      <div className="sidebar-note">
        <span className="demo-dot" /> Datos de demostración
        <p>Tu inventario, siempre a mano.</p>
      </div>
    </>
  );

  if (route !== activeRoute)
    return <Navigate to={route ? "/inicio" : "/productos"} replace />;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <Link className="brand" to="/inicio">
          <span className="brand-icon">
            <BarcodeOutlined />
          </span>
          <span>
            Easy<span className="brand-light">Sell</span>
          </span>
        </Link>
        {sidebarBody}
      </aside>
      <div className="workspace">
        <header className="workspace-header">
          <div className="workspace-title">
            <Button
              className="mobile-menu-button"
              aria-label="Abrir menú"
              icon={<MenuOutlined />}
              onClick={() => setNavigationOpen(true)}
            />
            <span>
              Mi negocio <span className="header-divider">/</span>{" "}
              <strong>
                {available.find((module) => module.key === activeRoute)?.label}
              </strong>
            </span>
          </div>
          <Dropdown
            trigger={["click"]}
            menu={{
              items: [
                // Only administrators get the sold-out notifications
                ...(isAdmin && pushSupported()
                  ? [
                      {
                        key: "notifications",
                        label: "Activar notificaciones de agotados",
                        onClick: () => {
                          enablePushNotifications().then(
                            () => void message.success("Recibirás un aviso cuando una venta agote un producto."),
                            (error: Error) => void message.error(error.message),
                          );
                        },
                      },
                    ]
                  : []),
                {
                  key: "logout",
                  label: "Cerrar sesión",
                  onClick: () => {
                    // Before logout: removing the subscription needs the session
                    disablePushNotifications()
                      .then(logout)
                      .catch((error: Error) => void message.error(error.message));
                  },
                },
              ],
            }}
          >
            <Button type="text" className="profile-button">
              <Avatar
                size={32}
                style={{ background: "#edf2ff", color: "#2452d6" }}
              >
                {store.user.name.charAt(0)}
              </Avatar>
              <span className="profile-copy">
                {store.user.name}
                <small>{store.user.role}</small>
              </span>
            </Button>
          </Dropdown>
        </header>
        <main className="main-content">
          {store.storageWarning && (
            <Alert
              className="storage-alert"
              type="warning"
              title={store.storageWarning}
              showIcon
            />
          )}
          <Routes>
            <Route
              path="inicio"
              element={<DashboardPage store={store} navigate={navigate} />}
            />
            <Route path="productos" element={<ProductsPage />} />
            <Route path="ventas" element={<SalesPage />} />
            <Route
              path="caja"
              element={
                <CashPage />
              }
            />
            <Route
              path="movimientos"
              element={<MovementsPage />}
            />
            <Route
              path="discrepancias"
              element={<DiscrepanciesPage store={store} />}
            />
            <Route path="reportes" element={<ReportsPage store={store} />} />
            <Route path="usuarios" element={<UsersPage />} />
          </Routes>
          <footer className="page-footer">
            <span>
              <span className="demo-dot" /> Demostración interactiva
            </span>
            <span>Datos guardados en este navegador</span>
          </footer>
        </main>
      </div>
      <Drawer
        classNames={{ section: "navigation-drawer" }}
        title={
          <span>
            Easy<span className="brand-light">Sell</span>
          </span>
        }
        placement="left"
        open={navigationOpen}
        onClose={() => setNavigationOpen(false)}
      >
        {sidebarBody}
      </Drawer>
      <nav className="mobile-bottom-nav" aria-label="Navegación principal">
        {available.slice(0, 3).map((module) => (
          <Link
            key={module.key}
            to={`/${module.key}`}
            aria-current={activeRoute === module.key ? "page" : undefined}
          >
            {module.icon}
            <span>{module.label}</span>
          </Link>
        ))}
        <button onClick={() => setNavigationOpen(true)}>
          <MenuOutlined />
          <span>Más</span>
        </button>
      </nav>
    </div>
  );
}
