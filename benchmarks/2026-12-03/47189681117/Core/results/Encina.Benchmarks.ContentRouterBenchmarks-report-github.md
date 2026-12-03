```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 680.0 ns |   4.33 ns |  2.58 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 468.7 ns |   7.60 ns |  4.52 ns |  0.69 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 469.5 ns |   6.58 ns |  3.92 ns |  0.69 |    0.01 | 0.0339 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 757.1 ns |  18.72 ns | 12.38 ns |  1.11 |    0.02 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 760.2 ns |  10.03 ns |  6.64 ns |  1.12 |    0.01 | 0.0601 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 203.4 ns |  10.28 ns |  6.80 ns |  0.30 |    0.01 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 349.2 ns |  19.95 ns | 13.19 ns |  0.51 |    0.02 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 731.1 ns | 105.35 ns |  5.77 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 473.9 ns | 185.19 ns | 10.15 ns |  0.65 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 487.2 ns |  82.14 ns |  4.50 ns |  0.67 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 691.4 ns |  38.24 ns |  2.10 ns |  0.95 |    0.01 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 748.0 ns | 178.26 ns |  9.77 ns |  1.02 |    0.01 | 0.0601 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 196.6 ns |  55.59 ns |  3.05 ns |  0.27 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 322.4 ns |  69.09 ns |  3.79 ns |  0.44 |    0.01 | 0.0763 |    1280 B |        1.31 |
