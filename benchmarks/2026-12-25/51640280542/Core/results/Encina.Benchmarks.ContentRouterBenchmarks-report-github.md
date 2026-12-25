```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 792.8 ns |  12.14 ns |  8.03 ns |  1.00 |    0.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 548.9 ns |   6.44 ns |  4.26 ns |  0.69 |    0.01 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 537.7 ns |   4.69 ns |  3.10 ns |  0.68 |    0.01 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 835.6 ns |  10.67 ns |  7.06 ns |  1.05 |    0.01 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 831.1 ns |   5.83 ns |  3.85 ns |  1.05 |    0.01 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 256.5 ns |   7.88 ns |  5.21 ns |  0.32 |    0.01 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 452.3 ns |   6.36 ns |  4.21 ns |  0.57 |    0.01 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 797.8 ns | 241.07 ns | 13.21 ns |  1.00 |    0.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 546.0 ns | 160.74 ns |  8.81 ns |  0.68 |    0.01 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 529.3 ns | 105.76 ns |  5.80 ns |  0.66 |    0.01 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 839.7 ns | 118.61 ns |  6.50 ns |  1.05 |    0.02 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 841.9 ns | 162.87 ns |  8.93 ns |  1.06 |    0.02 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 253.7 ns | 114.29 ns |  6.26 ns |  0.32 |    0.01 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 443.0 ns | 111.45 ns |  6.11 ns |  0.56 |    0.01 | 0.0153 |    1280 B |        1.23 |
