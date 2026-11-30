import unittest

from tools.chat_reader_native_route import require_owned_reader


class NativeReaderAudienceTests(unittest.TestCase):
    def test_fixture_requires_the_same_only_online_profile(self):
        state={"Connected":True,"PlayerId":100,"SocialOnlineCount":1,"SocialNearbyCount":0}
        self.assertEqual(require_owned_reader(state),100)
        self.assertEqual(require_owned_reader(state,100),100)
        for changed in ({"SocialOnlineCount":2},{"SocialNearbyCount":1},{"PlayerId":101},{"Connected":False}):
            with self.assertRaises(AssertionError):require_owned_reader(state|changed,100)


if __name__=="__main__":unittest.main()
