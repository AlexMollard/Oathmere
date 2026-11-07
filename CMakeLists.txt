cmake_minimum_required(VERSION 3.25)
project(Oathmere LANGUAGES C CXX)
include(CTest)
# Engine is configured separately: its CMake source-root assumptions remain local.
add_subdirectory(server)
