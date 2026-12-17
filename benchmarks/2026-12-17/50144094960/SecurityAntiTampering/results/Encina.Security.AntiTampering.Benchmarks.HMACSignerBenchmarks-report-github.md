```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  2.343 μs |  0.2007 μs | 0.1327 μs |  1.30 |    0.08 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.519 μs |  0.0876 μs | 0.0580 μs |  1.39 |    0.05 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.509 μs |  0.1023 μs | 0.0609 μs |  1.39 |    0.05 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 35.195 μs |  0.2092 μs | 0.1094 μs | 19.47 |    0.58 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  1.809 μs |  0.0878 μs | 0.0581 μs |  1.00 |    0.00 | 0.0210 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  3.923 μs |  0.3024 μs | 0.2000 μs |  2.17 |    0.12 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  2.029 μs |  0.1596 μs | 0.1056 μs |  1.12 |    0.06 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |           |            |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  2.262 μs |  0.0167 μs | 0.0009 μs |  1.22 |    0.06 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  2.650 μs |  2.4389 μs | 0.1337 μs |  1.42 |    0.10 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  2.485 μs |  0.0579 μs | 0.0032 μs |  1.34 |    0.07 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 36.359 μs | 24.6881 μs | 1.3532 μs | 19.55 |    1.19 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  1.864 μs |  2.0531 μs | 0.1125 μs |  1.00 |    0.00 | 0.0210 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  3.839 μs |  2.3435 μs | 0.1285 μs |  2.06 |    0.12 | 0.0420 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  2.061 μs |  1.5022 μs | 0.0823 μs |  1.11 |    0.07 | 0.0191 |    1.8 KB |        1.03 |
