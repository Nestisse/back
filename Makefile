EF = dotnet-ef
STARTUP = backend
CONTEXT = AppDB
PROJECT = Entities

.PHONY: migration

# Forcer le mode non-stub le temps de la commande : EF Core instancie le startup project
# et doit pouvoir résoudre DbContextOptions<AppDB> (voir Stub:Enabled).
migration:
	Stub__Enabled=false $(EF) migrations add $(name) --startup-project $(STARTUP) --context $(CONTEXT) --project $(PROJECT)