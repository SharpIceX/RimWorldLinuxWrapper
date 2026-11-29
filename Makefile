.DEFAULT_GOAL := build

.PHONY: all build clean cleanall

all: build

build:
	dotnet build --configuration Release

clean:
	dotnet clean --configuration Release

cleanall: clean
	@if [ -d .temp ]; then rm -rf .temp; fi
	@if [ -d .bin ]; then rm -rf .bin; fi
