import { useState, type ReactNode } from "react";
import { Alert, Button, Form, Modal } from "antd";
import type { NamePath } from "antd/es/form/interface";
import { ApiError } from "../../api/apiRequest";
import { errorText } from "../../format";

type AppFormModalProps<T> = {
  title: string;
  submitText: string;
  onSubmit: (values: T) => Promise<void>;
  onClose: () => void;
  children: ReactNode;
  initialValues?: Partial<T>;
  // API error code → field that shows it, e.g. { "product.barcode_already_exists": "barcode" }
  fieldErrors?: Record<string, NamePath<T>>;
};

// Form in a modal. On any error the modal stays open, so what was typed is kept.
export function AppFormModal<T extends object>({
  title,
  submitText,
  onSubmit,
  onClose,
  children,
  initialValues,
  fieldErrors = {},
}: AppFormModalProps<T>) {
  const [form] = Form.useForm<T>();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit(values: T) {
    setSaving(true);
    setError(null);
    try {
      await onSubmit(values);
    } catch (failure) {
      const field = failure instanceof ApiError && failure.code ? fieldErrors[failure.code] : undefined;
      if (field) form.setFields([{ name: field, errors: [(failure as ApiError).message] }]);
      else setError(errorText(failure));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Modal open centered title={title} onCancel={onClose} footer={null} mask={{ closable: false }}>
      <Form<T>
        form={form}
        layout="vertical"
        onFinish={submit}
        initialValues={initialValues}
        requiredMark="optional"
        scrollToFirstError
      >
        {error && (
          <Form.Item>
            <Alert type="error" showIcon title={error} />
          </Form.Item>
        )}
        {children}
        <div className="form-footer modal-actions">
          <Button onClick={onClose}>Cancelar</Button>
          <Button type="primary" htmlType="submit" loading={saving}>
            {submitText}
          </Button>
        </div>
      </Form>
    </Modal>
  );
}
