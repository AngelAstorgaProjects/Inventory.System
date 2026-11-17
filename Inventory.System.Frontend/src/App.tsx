import { App as AntApp, ConfigProvider } from 'antd'
import esES from 'antd/locale/es_ES'
import { InventoryApp } from './InventoryApp'
import './App.css'

export default function App() {
  return (
    <ConfigProvider locale={esES} theme={{
      token: {
        colorPrimary: '#2452d6', colorInfo: '#2452d6', borderRadius: 8,
        colorText: '#202124', colorTextSecondary: '#4b4d52', colorTextPlaceholder: '#74777d',
        colorBorder: '#ededee', colorBorderSecondary: '#f0f0f1',
        fontFamily: 'Arial, sans-serif', fontFamilyCode: 'Arial, sans-serif',
        fontSize: 16, fontSizeSM: 14, controlHeight: 44,
      },
      components: {
        Table: { headerBg: '#fdfdff', headerColor: '#383b41', rowHoverBg: '#fbfcff', cellPaddingBlock: 20, borderColor: '#f0f0f1' },
        Button: {
          colorPrimary: '#2452d6', colorPrimaryHover: '#416ce2',
          colorPrimaryActive: '#1b3faa', primaryColor: '#ffffff',
          primaryShadow: '0 3px 8px rgb(36 82 214 / 14%)',
        },
      },
    }}>
      <AntApp><InventoryApp /></AntApp>
    </ConfigProvider>
  )
}
