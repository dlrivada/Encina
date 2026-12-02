```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     |  2.334 μs |  0.1403 μs | 0.0928 μs |  1.28 |    0.06 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.358 μs |  0.0659 μs | 0.0392 μs |  1.29 |    0.05 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     |  2.302 μs |  0.1146 μs | 0.0682 μs |  1.26 |    0.05 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 33.414 μs |  0.9233 μs | 0.6107 μs | 18.34 |    0.66 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     |  1.824 μs |  0.0922 μs | 0.0610 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     |  3.828 μs |  0.3376 μs | 0.2233 μs |  2.10 |    0.13 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     |  1.997 μs |  0.0311 μs | 0.0185 μs |  1.10 |    0.04 | 0.1068 |    1.8 KB |        1.03 |
|                            |            |                |             |           |            |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | ShortRun   | 3              | 1           |  2.186 μs |  0.5036 μs | 0.0276 μs |  1.21 |    0.03 | 0.1068 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | ShortRun   | 3              | 1           |  2.378 μs |  1.8239 μs | 0.1000 μs |  1.32 |    0.05 | 0.1068 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | ShortRun   | 3              | 1           |  2.364 μs |  0.5410 μs | 0.0297 μs |  1.31 |    0.03 | 0.1106 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | ShortRun   | 3              | 1           | 33.068 μs | 18.5781 μs | 1.0183 μs | 18.33 |    0.59 | 0.0610 |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | ShortRun   | 3              | 1           |  1.805 μs |  0.6823 μs | 0.0374 μs |  1.00 |    0.00 | 0.1068 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | ShortRun   | 3              | 1           |  3.639 μs |  0.4762 μs | 0.0261 μs |  2.02 |    0.04 | 0.2098 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | ShortRun   | 3              | 1           |  1.997 μs |  0.2577 μs | 0.0141 μs |  1.11 |    0.02 | 0.1068 |    1.8 KB |        1.03 |
