Product logos for the order form PDF / Word.

Where logos live now
  Upload a logo on the Admin Panel's product form (Product Catalog > Add / Edit product > Logo); module logos are on
  the product's Module / Solutions card. The Admin API saves the PNG as a file in the logo folder (appsettings
  OrderFormPdf:LogoPath, by default storage/assets/logos, e.g. D:\storage\assets\logos on the server) and the
  database keeps its path (dbo.Products.LogoPath, e.g. product-3.png). The User API prints the PDF / Word logo from it.

  One-time move of the older logos into that folder: sage-admin/backend/database/Scripts/Move-Logos.ps1
  (source files product-{Code}.png in sage-admin/backend/database/Logos).

Files here (originals)
  linkedin-sales-navigator.png   LinkedIn
  greythr.png                    greytHR (made from greythr.svg, 800 x 380)
  zoho.png                       Zoho - SMALL (154 x 83): replace with a larger PNG from Zoho's brand page
  freshworks.png                 Freshworks - put the file here (the logo was only pasted in the chat)

Logo rules: PNG, transparent background, wide (about 600 x 150 px or larger), under 1 MB.
