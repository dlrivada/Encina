```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Sign_SHA256_MediumPayload  | Job-YFEFPZ | 10             | Default     | 3           |  3.397 μs | 0.0068 μs | 0.0041 μs |  1.25 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  3.682 μs | 0.0187 μs | 0.0111 μs |  1.35 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  3.672 μs | 0.0105 μs | 0.0069 μs |  1.35 |    0.00 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | Job-YFEFPZ | 10             | Default     | 3           | 48.152 μs | 0.1030 μs | 0.0681 μs | 17.66 |    0.04 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | Job-YFEFPZ | 10             | Default     | 3           |  2.726 μs | 0.0076 μs | 0.0045 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | Job-YFEFPZ | 10             | Default     | 3           |  5.777 μs | 0.0393 μs | 0.0234 μs |  2.12 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | Job-YFEFPZ | 10             | Default     | 3           |  3.037 μs | 0.0118 μs | 0.0070 μs |  1.11 |    0.00 | 0.0191 |    1.8 KB |        1.03 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| Sign_SHA256_MediumPayload  | MediumRun  | 15             | 2           | 10          |  3.381 μs | 0.0152 μs | 0.0208 μs |  1.23 |    0.01 | 0.0191 |   1.75 KB |        1.00 |
| Sign_SHA384_SmallPayload   | MediumRun  | 15             | 2           | 10          |  3.720 μs | 0.0076 μs | 0.0113 μs |  1.35 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
| Sign_SHA512_SmallPayload   | MediumRun  | 15             | 2           | 10          |  3.717 μs | 0.0179 μs | 0.0262 μs |  1.35 |    0.01 | 0.0191 |   1.87 KB |        1.07 |
| Sign_SHA256_LargePayload   | MediumRun  | 15             | 2           | 10          | 48.128 μs | 0.0558 μs | 0.0745 μs | 17.49 |    0.11 |      - |   1.75 KB |        1.00 |
| Sign_SHA256_SmallPayload   | MediumRun  | 15             | 2           | 10          |  2.752 μs | 0.0115 μs | 0.0164 μs |  1.00 |    0.00 | 0.0191 |   1.75 KB |        1.00 |
| SignAndVerify_Roundtrip    | MediumRun  | 15             | 2           | 10          |  5.791 μs | 0.0104 μs | 0.0153 μs |  2.10 |    0.01 | 0.0381 |   3.48 KB |        1.99 |
| Verify_SHA256_SmallPayload | MediumRun  | 15             | 2           | 10          |  3.049 μs | 0.0070 μs | 0.0098 μs |  1.11 |    0.01 | 0.0191 |    1.8 KB |        1.03 |
