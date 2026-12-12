import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import summarize_tests as st  # noqa: E402

XML = """<?xml version="1.0"?>
<test-run total="3" passed="1" failed="1" skipped="1">
  <test-suite><test-case fullname="A.Pass" result="Passed"/>
  <test-case fullname="A.Fail" result="Failed"><failure><message>Expected 1
but was 2</message></failure></test-case></test-suite>
</test-run>"""


class SummaryTests(unittest.TestCase):
    def test_summary(self):
        with tempfile.TemporaryDirectory() as t:
            with open(os.path.join(t, "r.xml"), "w") as f:
                f.write(XML)
            s = st.summarize(st.collect(t), 10)
            self.assertIn("1 passed, 1 failed, 1 skipped, 3 total", s)
            self.assertIn("`A.Fail`: Expected 1", s)
            self.assertNotIn("but was", s)

    def test_no_results(self):
        with tempfile.TemporaryDirectory() as t:
            self.assertIn("No test results", st.summarize(st.collect(t), 10))


if __name__ == "__main__":
    unittest.main()
