```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 726.1 ns |   6.25 ns |  3.27 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 500.6 ns |   8.62 ns |  5.70 ns |  0.69 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 493.8 ns |   6.29 ns |  3.74 ns |  0.68 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 785.2 ns |  15.68 ns |  9.33 ns |  1.08 |    0.01 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 788.3 ns |  24.97 ns | 16.51 ns |  1.09 |    0.02 | 0.0601 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 217.5 ns |   3.49 ns |  2.31 ns |  0.30 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 374.4 ns |   5.31 ns |  3.51 ns |  0.52 |    0.01 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 746.9 ns | 230.10 ns | 12.61 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 506.5 ns |  47.15 ns |  2.58 ns |  0.68 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 518.1 ns | 516.42 ns | 28.31 ns |  0.69 |    0.03 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 791.4 ns |  79.48 ns |  4.36 ns |  1.06 |    0.02 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 800.7 ns | 213.67 ns | 11.71 ns |  1.07 |    0.02 | 0.0601 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 219.1 ns |  81.58 ns |  4.47 ns |  0.29 |    0.01 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 368.6 ns |  92.97 ns |  5.10 ns |  0.49 |    0.01 | 0.0763 |    1280 B |        1.31 |
