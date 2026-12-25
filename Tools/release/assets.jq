(.assets | map(.name) | sort) == ([$zip, "package.json"] | sort)
