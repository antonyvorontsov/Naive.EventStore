.PHONY: help restore build test test-unit test-integration pack format format-check lint

help:
	@printf '%s\n' \
	  'make restore           Restore solution dependencies' \
	  'make build             Build the solution in Release' \
	  'make test              Run all tests (requires Docker)' \
	  'make test-unit         Run unit tests without Docker' \
	  'make test-integration  Run PostgreSQL tests (requires Docker)' \
	  'make pack              Build Release packages' \
	  'make lint              Check formatting and run Release build analyzers' \
	  'make format            Apply .NET formatting and style fixes' \
	  'make format-check      Check formatting without editing source files'

restore:
	dotnet restore

build: restore
	dotnet build -c Release --no-restore

test-unit:
	dotnet test tests/Naive.EventStore.UnitTests -c Release

# Local development used Colima for Docker. Testcontainers needs both the host and VM socket paths.
COLIMA_SOCKET := $(HOME)/.colima/default/docker.sock
ifeq ($(DOCKER_HOST),)
ifneq ($(wildcard $(COLIMA_SOCKET)),)
test test-integration: export DOCKER_HOST := unix://$(COLIMA_SOCKET)
test test-integration: export TESTCONTAINERS_DOCKER_SOCKET_OVERRIDE ?= /var/run/docker.sock
endif
endif

test: build
	dotnet test -c Release --no-build

test-integration: build
	dotnet test tests/Naive.EventStore.IntegrationTests -c Release --no-build

pack: build
	dotnet pack -c Release --no-build

lint: format-check build

format: restore
	dotnet format Naive.EventStore.slnx --no-restore

format-check: restore
	dotnet format Naive.EventStore.slnx --no-restore --verify-no-changes
