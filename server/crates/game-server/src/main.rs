use std::io::{self, Write};

fn main() {
    println!("NextCrime dedicated server — development skeleton");
    println!("Status: starting; gameplay networking is not implemented.");
    if let Err(error) = io::stdout().flush() {
        eprintln!("failed to flush startup output: {error}");
        std::process::exit(1);
    }
}

#[cfg(test)]
mod tests {
    #[test]
    fn server_package_is_testable() {
        assert_eq!(2 + 2, 4);
    }
}
