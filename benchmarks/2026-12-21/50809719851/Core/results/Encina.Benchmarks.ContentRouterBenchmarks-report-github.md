```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,155.9 ns |   8.15 ns | 5.39 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   656.7 ns |   3.49 ns | 2.08 ns |  0.57 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   650.5 ns |   3.57 ns | 2.36 ns |  0.56 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,236.3 ns |   4.86 ns | 2.54 ns |  1.07 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,231.7 ns |  10.86 ns | 7.19 ns |  1.07 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   352.7 ns |   4.25 ns | 2.81 ns |  0.31 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   628.1 ns |  10.39 ns | 6.87 ns |  0.54 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,170.4 ns |  64.36 ns | 3.53 ns |  1.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   648.4 ns |  42.46 ns | 2.33 ns |  0.55 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   668.2 ns |   7.17 ns | 0.39 ns |  0.57 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,249.4 ns |  32.18 ns | 1.76 ns |  1.07 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,231.6 ns |  50.34 ns | 2.76 ns |  1.05 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   364.8 ns |  27.74 ns | 1.52 ns |  0.31 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   600.2 ns | 110.51 ns | 6.06 ns |  0.51 | 0.0763 |    1280 B |        1.42 |
