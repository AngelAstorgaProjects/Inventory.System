import { useEffect, useState } from "react";
import { Alert, Descriptions, Modal, Spin, type DescriptionsProps } from "antd";
import { errorText } from "../../format";

type AppDetailModalProps<T, TId extends number | string> = {
  title: string;
  id: TId;
  // Must be stable (a module function): it runs again whenever it changes.
  load: (id: TId) => Promise<T>;
  items: (record: T) => DescriptionsProps["items"];
  onClose: () => void;
};

// Asks the API for the record instead of reusing the list row, so the data is current.
export function AppDetailModal<T, TId extends number | string = number>({
  title,
  id,
  load,
  items,
  onClose,
}: AppDetailModalProps<T, TId>) {
  const [record, setRecord] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    load(id).then(
      (loaded) => current && setRecord(loaded),
      (failure) => current && setError(errorText(failure)),
    );
    return () => {
      current = false;
    };
  }, [id, load]);

  return (
    <Modal centered open title={title} footer={null} onCancel={onClose}>
      {error && <Alert type="error" showIcon title={error} />}
      {!error && !record && <Spin className="full-width" />}
      {record && <Descriptions column={1} items={items(record)} />}
    </Modal>
  );
}
