```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 888.7 ns |   2.56 ns | 1.69 ns |  1.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 623.0 ns |   4.92 ns | 2.93 ns |  0.70 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 626.3 ns |   3.10 ns | 2.05 ns |  0.70 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 944.0 ns |   3.79 ns | 1.98 ns |  1.06 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 982.7 ns |   9.42 ns | 5.61 ns |  1.11 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 269.7 ns |   3.62 ns | 2.39 ns |  0.30 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 468.3 ns |   9.27 ns | 6.13 ns |  0.53 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 892.6 ns |  41.89 ns | 2.30 ns |  1.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 629.3 ns | 127.08 ns | 6.97 ns |  0.70 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 686.5 ns |  25.91 ns | 1.42 ns |  0.77 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 942.1 ns |  40.18 ns | 2.20 ns |  1.06 | 0.0601 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 944.5 ns |   3.75 ns | 0.21 ns |  1.06 | 0.0601 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 272.5 ns |  10.21 ns | 0.56 ns |  0.31 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 456.0 ns |  13.54 ns | 0.74 ns |  0.51 | 0.0763 |    1280 B |        1.31 |
