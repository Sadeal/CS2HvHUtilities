cmake_minimum_required(VERSION 3.20)
project(CS2HvHUtilitiesMM LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(METAMOD_SOURCE_DIR "" CACHE PATH "Path to a Metamod:Source checkout with submodules")

if(NOT EXISTS "${METAMOD_SOURCE_DIR}/core/ISmmPlugin.h" OR
   NOT EXISTS "${METAMOD_SOURCE_DIR}/third_party/khook/include/khook.hpp")
    message(FATAL_ERROR "Set METAMOD_SOURCE_DIR to a Metamod:Source checkout with its KHook submodule")
endif()

add_library(CS2HvHUtilitiesMM SHARED src/plugin.cpp)
target_include_directories(CS2HvHUtilitiesMM PRIVATE
    "${METAMOD_SOURCE_DIR}/core"
    "${METAMOD_SOURCE_DIR}/third_party/khook/include"
)
target_compile_definitions(CS2HvHUtilitiesMM PRIVATE META_NO_HL2SDK)
