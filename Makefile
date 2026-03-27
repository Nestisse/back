EF = dotnet ef
STARTUP = backend
CONTEXT = AppDB
PROJECT = Entities

.PHONY: migration

migration:
	$(EF) migrations add $(name) --startup-project $(STARTUP) --context $(CONTEXT) --project $(PROJECT)