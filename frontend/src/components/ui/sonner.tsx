import { Toaster as Sonner, type ToasterProps } from "sonner"
import { CircleCheckIcon, InfoIcon, TriangleAlertIcon, OctagonXIcon, Loader2Icon } from "lucide-react"

const Toaster = ({ ...props }: ToasterProps) => {
  return (
    <Sonner
      // a aplicacao e sempre escura (class="dark" no index.html)
      theme="dark"
      className="toaster group"
      icons={{
        success: (
          <CircleCheckIcon className="size-4" />
        ),
        info: (
          <InfoIcon className="size-4" />
        ),
        warning: (
          <TriangleAlertIcon className="size-4" />
        ),
        error: (
          <OctagonXIcon className="size-4" />
        ),
        loading: (
          <Loader2Icon className="size-4 animate-spin" />
        ),
      }}
      style={
        {
          "--normal-bg": "var(--popover)",
          "--normal-text": "var(--popover-foreground)",
          "--normal-border": "var(--border)",
          "--border-radius": "var(--radius)",
          // largura do aviso (o padrao do Sonner e 356px)
          "--width": "240px",
        } as React.CSSProperties
      }
      toastOptions={{
        classNames: {
          // aviso compacto: menos espaco interno e texto menor
          toast: "cn-toast !py-2.5 !px-3 !text-xs !gap-2",
        },
      }}
      {...props}
    />
  )
}

export { Toaster }
