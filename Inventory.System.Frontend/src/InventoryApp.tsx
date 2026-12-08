import { useEffect, useState } from "react";
import { App, Avatar, Button, Drawer, Dropdown, Menu } from "antd";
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
  AuditOutlined,
  BarcodeOutlined,
  HomeOutlined,
  MailOutlined,
  MenuOutlined,
  ShoppingCartOutlined,
  SwapOutlined,
  TeamOutlined,
  WalletOutlined,
} from "@ant-design/icons";
import { USER_ROLE_LABELS } from "./shared/constants/role.labels";
import { colors } from "./theme";
import { LoginPage } from "./features/auth/login/LoginPage";
import { ProductsPage } from "./features/products/list/ProductsPage";
import { DashboardPage } from "./features/dashboard/DashboardPage";
import { offlineDb } from "./features/offline/offlineDb";
import { blocksLogout } from "./features/offline/offlineSales";
import { startSync, sync } from "./features/offline/offlineStore";
import { SalesPage } from "./features/sales/SalesPage";
import { ScanForSalePage } from "./features/sales/scan/ScanForSalePage";
import { CashPage } from "./features/cash/CashPage";
import { MovementsPage } from "./features/movements/list/MovementsPage";
import { DiscrepanciesPage } from "./features/discrepancies/list/DiscrepanciesPage";
import { UsersPage } from "./features/users/list/UsersPage";
import { ReportSchedulesPage } from "./features/reports/list/ReportSchedulesPage";

const modules = [
  { key: "inicio", label: "Inicio", icon: <HomeOutlined /> },
  { key: "productos", label: "Productos", icon: <AppstoreOutlined /> },
  { key: "ventas", label: "Ventas", icon: <ShoppingCartOutlined /> },
  { key: "caja", label: "Caja", icon: <WalletOutlined /> },
  // After the modules of the bottom bar, and only in the menu of the phone
  { key: "escanear", label: "Escanear para venta", icon: <BarcodeOutlined />, className: "mobile-only" },
  { key: "movimientos", label: "Movimientos", icon: <SwapOutlined /> },
  { key: "discrepancias", label: "Discrepancias", icon: <AuditOutlined /> },
  { key: "usuarios", label: "Usuarios y roles", icon: <TeamOutlined /> },
  { key: "reportes", label: "Configuración de reportes", icon: <MailOutlined /> },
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
  const session = useSession();
  const { logout } = session;
  // RequireAuth only renders this with a user.
  const user = session.user!;
  const isAdmin = useIsAdmin();
  const { message, modal } = App.useApp();
  const location = useLocation();
  const route = location.pathname.slice(1);
  const go = useNavigate();
  useEffect(() => startSync(user), [user]);
  const [navigationOpen, setNavigationOpen] = useState(false);
  function navigate(key: string) {
    void go(`/${key}`);
    setNavigationOpen(false);
    window.scrollTo({ top: 0 });
  }
  async function signOut() {
    if (blocksLogout(await offlineDb.getPending().catch(() => []), user.id)) {
      modal.confirm({
        title: "Tienes ventas sin sincronizar",
        content: "Solo tú o un administrador pueden enviarlas desde este dispositivo. Sincronízalas antes de cerrar sesión.",
        okText: "Sincronizar ahora",
        cancelText: "Volver",
        onOk: () => sync(user),
      });
      return;
    }
    // Before logout: removing the subscription needs the session
    await disablePushNotifications();
    await logout();
  }
  // Only hides the modules; the API answers 403 to a clerk
  const adminOnly = ["inicio", "usuarios", "movimientos", "discrepancias", "reportes"];
  const available = modules.filter(
    (module) => !adminOnly.includes(module.key) || isAdmin,
  );
  const home = isAdmin ? "inicio" : "ventas";
  const activeRoute = available.some((module) => module.key === route)
    ? route
    : home;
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
        <p>Tu inventario, siempre a mano.</p>
      </div>
    </>
  );

  if (route !== activeRoute)
    return <Navigate to={`/${home}`} replace />;

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <Link className="brand" to={`/${home}`}>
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
                    signOut().catch((error: Error) => void message.error(error.message));
                  },
                },
              ],
            }}
          >
            <Button type="text" className="profile-button">
              <Avatar
                size={32}
                style={{ background: colors.primarySoft, color: colors.primary }}
              >
                {user.name.charAt(0)}
              </Avatar>
              <span className="profile-copy">
                {user.name} {user.lastName}
                <small>{USER_ROLE_LABELS[user.role]}</small>
              </span>
            </Button>
          </Dropdown>
        </header>
        <main className="main-content">
          <Routes>
            <Route
              path="inicio"
              element={<DashboardPage />}
            />
            <Route path="productos" element={<ProductsPage />} />
            <Route path="ventas" element={<SalesPage />} />
            <Route path="escanear" element={<ScanForSalePage />} />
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
            {/* The key lets a link to a count work from inside the page too */}
            <Route path="discrepancias" element={<DiscrepanciesPage key={location.key} />} />
            <Route path="usuarios" element={<UsersPage />} />
            <Route path="reportes" element={<ReportSchedulesPage />} />
          </Routes>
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
