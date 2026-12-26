.assets |
type == "array" and
all(.[]; type == "object") and
(map(.name) | sort) == ([$zip, "package.json"] | sort)
