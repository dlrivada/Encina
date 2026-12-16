```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,116.9 ns |   4.29 ns | 2.55 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   645.6 ns |   6.27 ns | 3.73 ns |  0.58 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   645.2 ns |  11.40 ns | 7.54 ns |  0.58 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,210.1 ns |   3.99 ns | 2.37 ns |  1.08 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,216.7 ns |  11.45 ns | 6.81 ns |  1.09 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   361.9 ns |   7.47 ns | 4.94 ns |  0.32 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   633.0 ns |  12.37 ns | 8.18 ns |  0.57 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,163.3 ns | 111.56 ns | 6.11 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   657.0 ns | 108.20 ns | 5.93 ns |  0.56 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   673.5 ns |  22.21 ns | 1.22 ns |  0.58 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,239.7 ns | 172.45 ns | 9.45 ns |  1.07 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,214.0 ns | 113.58 ns | 6.23 ns |  1.04 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   363.7 ns |  68.48 ns | 3.75 ns |  0.31 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   609.3 ns |  93.14 ns | 5.11 ns |  0.52 | 0.0763 |    1280 B |        1.42 |
