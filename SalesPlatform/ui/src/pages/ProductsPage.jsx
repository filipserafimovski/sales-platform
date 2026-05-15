import {
  BarChart3,
  BriefcaseBusiness,
  ClipboardList,
  Plus,
  Search,
} from "lucide-react";
import {
  useDeferredValue,
  useEffect,
  useState,
} from "react";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
} from "@/components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import { Skeleton } from "@/components/ui/skeleton";
import {
  TableCell,
  TableRow,
} from "@/components/ui/table";
import { Textarea } from "@/components/ui/textarea";
import {
  formatDate,
  formatMoney,
} from "@/lib/utils";
import { operationalPageSize } from "@/lib/app-constants";
import {
  getSortParams,
  shouldShowDescriptionDisclosure,
  sortableColumn,
} from "@/lib/app-helpers";
import {
  ConfirmationDialog,
  DataShell,
  EmptyState,
  Field,
  OperationalCue,
  Page,
  Pager,
  RowActionMenu,
  RowTable,
  TableCard,
} from "@/components/app/shared";

export function ProductsPage({ api, currentRole, toast }) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(operationalPageSize);
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const [sort, setSort] = useState({ sortBy: "CreatedAt", sortDirection: "desc" });
  const [state, setState] = useState({ data: null, error: "", loading: true });
  const [modal, setModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [editingProduct, setEditingProduct] = useState(null);
  const [descriptionProduct, setDescriptionProduct] = useState(null);
  const [deletingProduct, setDeletingProduct] = useState(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    setPage(1);
  }, [deferredQuery]);

  useEffect(() => {
    let active = true;
    setState((current) => ({ ...current, loading: true, error: "" }));

    api
      .getProducts({
        page,
        pageSize,
        search: deferredQuery.trim() || null,
        ...getSortParams(sort),
      })
      .then((data) => {
        if (!active) {
          return;
        }

        setState({ data, error: "", loading: false });
      })
      .catch((error) => {
        if (!active) {
          return;
        }

        setState({
          data: null,
          error: error instanceof Error ? error.message : String(error),
          loading: false,
        });
      });

    return () => {
      active = false;
    };
  }, [api, deferredQuery, page, pageSize, sort]);

  async function refreshProducts() {
    const data = await api.getProducts({
      page,
      pageSize,
      search: deferredQuery.trim() || null,
      ...getSortParams(sort),
    });
    setState({ data, error: "", loading: false });
  }

  async function confirmDeleteProduct() {
    if (!deletingProduct || deleting) {
      return;
    }

    setDeleting(true);
    try {
      await api.softDeleteProduct(deletingProduct.id);
      setDeletingProduct(null);
      toast.show("Product deleted.");
      await refreshProducts();
    } catch (error) {
      toast.show(error instanceof Error ? error.message : String(error), "danger");
    } finally {
      setDeleting(false);
    }
  }

  return (
    <Page
      title="Product catalog"
      description="Catalog and pricing"
      action={
        currentRole === "Admin" ? (
          <Button onClick={() => setModal(true)}>
            <Plus className="h-4 w-4" />
            Create product
          </Button>
        ) : null
      }
    >
      {state.error ? (
        <EmptyState title="Products unavailable" description={state.error} />
      ) : (
        <div className="space-y-3">
          <OperationalCue
            items={[
              { label: "Catalog", description: "Maintain product SKUs", icon: BriefcaseBusiness },
              { label: "Pricing", description: "Used on order line items", icon: BarChart3 },
              { label: "Descriptions", description: "Open full copy on demand", icon: ClipboardList },
            ]}
          />
          <TableCard title="Catalog" className="w-full max-w-[1280px] border-white/8 shadow-none">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
              <InputGroup className="h-8 w-full border-white/10 bg-[var(--field)] sm:w-[260px]">
                <InputGroupAddon>
                  <Search className="h-3.5 w-3.5" />
                </InputGroupAddon>
                <InputGroupInput
                  className="h-8 text-xs text-white placeholder:text-slate-500"
                  placeholder="Search products"
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                />
              </InputGroup>
            </div>
            <DataShell loading={state.loading} skeleton={<Skeleton className="h-[420px]" />}>
              <div className="grid grid-cols-2 gap-2 sm:hidden">
                {(state.data?.items || []).map((product) => (
                  <Card key={product.id} size="sm">
                    <CardContent className="space-y-1.5 px-2.5 py-2.5">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="truncate text-xs font-medium text-white">{product.name}</p>
                          <p className="line-clamp-2 text-[10px] text-slate-400">{product.description || "—"}</p>
                        </div>
                        <p className="shrink-0 text-xs text-white">{formatMoney(product.price)}</p>
                      </div>
                      <p className="text-[10px] text-slate-400">{formatDate(product.createdAt)}</p>
                      {currentRole === "Admin" ? (
                        <div className="flex justify-end">
                          <RowActionMenu
                            items={[
                              shouldShowDescriptionDisclosure(product.description)
                                ? { label: "See description", onSelect: () => setDescriptionProduct(product) }
                                : null,
                              { label: "Edit", onSelect: () => setEditingProduct(product) },
                              { label: "Delete", destructive: true, onSelect: () => setDeletingProduct(product) },
                            ]}
                          />
                        </div>
                      ) : shouldShowDescriptionDisclosure(product.description) ? (
                        <div className="flex justify-end">
                          <Button
                            className="h-7 px-2 text-[10px]"
                            size="sm"
                            variant="ghost"
                            onClick={() => setDescriptionProduct(product)}
                          >
                            See more
                          </Button>
                        </div>
                      ) : null}
                    </CardContent>
                  </Card>
                ))}
              </div>
              <div className="hidden sm:block">
                <RowTable
                  columns={
                    currentRole === "Admin"
                      ? [
                          sortableColumn("Product", "Name", sort, setSort, setPage),
                          "Description",
                          sortableColumn("Price", "Price", sort, setSort, setPage),
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                          "Actions",
                        ]
                      : [
                          sortableColumn("Product", "Name", sort, setSort, setPage),
                          "Description",
                          sortableColumn("Price", "Price", sort, setSort, setPage),
                          sortableColumn("Created", "CreatedAt", sort, setSort, setPage, "desc"),
                        ]
                  }
                  rows={(state.data?.items || []).map((product) => (
                    <TableRow key={product.id} className="border-white/10 hover:bg-[var(--panel-soft-strong)]">
                      <TableCell className="w-[22%] px-3 py-3 font-medium text-white">{product.name}</TableCell>
                      <TableCell className="w-[42%] max-w-0 px-3 py-3 text-slate-400">
                        <div className="grid min-w-0 grid-cols-[minmax(0,1fr)_auto] items-center gap-3">
                          <span className="min-w-0 truncate">{product.description || "—"}</span>
                          {shouldShowDescriptionDisclosure(product.description) ? (
                            <Button
                              className="h-7 shrink-0 rounded-full border border-[rgba(59,179,255,0.28)] bg-[rgba(18,86,215,0.12)] px-2.5 text-[11px] text-blue-100 hover:bg-[rgba(18,86,215,0.24)] hover:text-white"
                              size="sm"
                              type="button"
                              variant="outline"
                              onClick={() => setDescriptionProduct(product)}
                            >
                              See more
                            </Button>
                          ) : null}
                        </div>
                      </TableCell>
                      <TableCell className="w-[13%] px-3 py-3 text-white">{formatMoney(product.price)}</TableCell>
                      <TableCell className="w-[13%] px-3 py-3 text-slate-400">{formatDate(product.createdAt)}</TableCell>
                      {currentRole === "Admin" ? (
                        <TableCell className="px-3 py-3">
                          <RowActionMenu
                            items={[
                              { label: "Edit", onSelect: () => setEditingProduct(product) },
                              { label: "Delete", destructive: true, onSelect: () => setDeletingProduct(product) },
                            ]}
                          />
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                />
              </div>
              <Pager
                page={page}
                pageSize={pageSize}
                setPage={setPage}
                setPageSize={setPageSize}
                totalPages={state.data?.totalPages || 1}
              />
            </DataShell>
          </TableCard>
        </div>
      )}
      <Dialog open={Boolean(descriptionProduct)} onOpenChange={(open) => !open && setDescriptionProduct(null)}>
        <DialogContent className="w-[min(94vw,620px)]">
          {descriptionProduct ? (
            <>
              <DialogHeader>
                <DialogDescription>Product description</DialogDescription>
                <DialogTitle>{descriptionProduct.name}</DialogTitle>
              </DialogHeader>
              <div className="rounded-xl border border-white/10 bg-[var(--panel-soft)] p-4 text-sm leading-6 text-slate-200">
                {descriptionProduct.description || "No description provided."}
              </div>
            </>
          ) : null}
        </DialogContent>
      </Dialog>
      <Dialog open={modal} onOpenChange={setModal}>
        <DialogContent className="w-[min(94vw,560px)]">
          <DialogHeader>
            <DialogTitle>Create product</DialogTitle>
            <DialogDescription>Admin-only catalog creation.</DialogDescription>
          </DialogHeader>
          <form
            className="space-y-4"
            onSubmit={async (event) => {
              event.preventDefault();
              const formData = new FormData(event.currentTarget);
              setSaving(true);
              try {
                await api.createProduct({
                  description: formData.get("description") || null,
                  name: formData.get("name"),
                  price: Number(formData.get("price")),
                });
                setModal(false);
                toast.show("Product created.");
                await refreshProducts();
              } catch (error) {
                toast.show(error instanceof Error ? error.message : String(error), "danger");
              } finally {
                setSaving(false);
              }
            }}
          >
            <Field label="Name">
              <Input name="name" required />
            </Field>
            <Field label="Description">
              <Textarea name="description" />
            </Field>
            <Field label="Price">
              <Input min={0} step="0.01" inputMode="decimal" name="price" required type="number" />
            </Field>
            <div className="flex justify-end gap-3">
              <Button variant="ghost" type="button" onClick={() => setModal(false)}>
                Cancel
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? "Creating..." : "Create product"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
      <Dialog open={Boolean(editingProduct)} onOpenChange={(open) => !open && setEditingProduct(null)}>
        <DialogContent className="w-[min(94vw,560px)]">
          <DialogHeader>
            <DialogTitle>Edit product</DialogTitle>
          </DialogHeader>
          {editingProduct ? (
            <form
              className="space-y-4"
              onSubmit={async (event) => {
                event.preventDefault();
                const formData = new FormData(event.currentTarget);
                setSaving(true);
                try {
                  const updatedProduct = {
                    ...editingProduct,
                    description: formData.get("description") || null,
                    name: formData.get("name"),
                    price: Number(formData.get("price")),
                  };

                  await api.updateProduct(editingProduct.id, {
                    description: updatedProduct.description,
                    name: updatedProduct.name,
                    price: updatedProduct.price,
                  });
                  setEditingProduct(null);
                  toast.show("Product updated.");
                  await refreshProducts();
                } catch (error) {
                  toast.show(error instanceof Error ? error.message : String(error), "danger");
                } finally {
                  setSaving(false);
                }
              }}
            >
              <Field label="Name">
                <Input defaultValue={editingProduct.name} name="name" required />
              </Field>
              <Field label="Description">
                <Textarea defaultValue={editingProduct.description || ""} name="description" />
              </Field>
              <Field label="Price">
                <Input
                  defaultValue={editingProduct.price}
                  min={0}
                  step="0.01"
                  inputMode="decimal"
                  name="price"
                  required
                  type="number"
                />
              </Field>
              <div className="flex justify-end gap-3">
                <Button variant="ghost" type="button" onClick={() => setEditingProduct(null)}>
                  Cancel
                </Button>
                <Button type="submit" disabled={saving}>
                  {saving ? "Saving..." : "Save changes"}
                </Button>
              </div>
            </form>
          ) : null}
        </DialogContent>
      </Dialog>
      <ConfirmationDialog
        open={Boolean(deletingProduct)}
        onOpenChange={(open) => !open && setDeletingProduct(null)}
        title="Delete product?"
        description={
          deletingProduct
            ? `Delete ${deletingProduct.name}? The backend will block this if any active employees are still assigned to the product. Restoring later only restores the product record.`
            : "Delete this product?"
        }
        confirmLabel={deleting ? "Deleting..." : "Delete product"}
        onConfirm={confirmDeleteProduct}
      />
    </Page>
  );
}
