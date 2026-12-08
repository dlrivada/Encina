```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.14 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  3.655 μs | 0.0188 μs | 0.0124 μs |  1.25 |    0.01 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  4.060 μs | 0.0422 μs | 0.0251 μs |  1.39 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  3.959 μs | 0.0137 μs | 0.0072 μs |  1.35 |    0.01 | 0.1068 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 50.025 μs | 0.0816 μs | 0.0427 μs | 17.08 |    0.08 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.929 μs | 0.0227 μs | 0.0150 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  6.265 μs | 0.0392 μs | 0.0233 μs |  2.14 |    0.01 | 0.2060 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  3.219 μs | 0.0055 μs | 0.0033 μs |  1.10 |    0.01 | 0.1068 |    1.8 KB |        1.03 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  3.735 μs | 0.3957 μs | 0.0217 μs |  1.20 |    0.01 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  3.930 μs | 0.1069 μs | 0.0059 μs |  1.27 |    0.00 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  3.915 μs | 0.1129 μs | 0.0062 μs |  1.26 |    0.00 | 0.1068 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 49.953 μs | 2.8019 μs | 0.1536 μs | 16.09 |    0.05 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  3.105 μs | 0.1083 μs | 0.0059 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  6.162 μs | 0.4437 μs | 0.0243 μs |  1.98 |    0.01 | 0.2060 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  3.330 μs | 0.1748 μs | 0.0096 μs |  1.07 |    0.00 | 0.1068 |    1.8 KB |        1.03 |
