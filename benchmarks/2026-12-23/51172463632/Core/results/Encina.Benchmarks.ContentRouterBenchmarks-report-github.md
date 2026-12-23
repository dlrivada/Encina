```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.40GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,058.9 ns |   4.75 ns | 3.14 ns |  1.00 | 0.0343 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   593.7 ns |   1.95 ns | 1.16 ns |  0.56 | 0.0210 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   591.5 ns |   3.28 ns | 2.17 ns |  0.56 | 0.0210 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,190.9 ns |   7.58 ns | 5.01 ns |  1.12 | 0.0362 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,198.1 ns |   9.52 ns | 6.29 ns |  1.13 | 0.0362 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   395.5 ns |   7.14 ns | 3.73 ns |  0.37 | 0.0229 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   621.6 ns |   8.49 ns | 5.62 ns |  0.59 | 0.0505 |    1280 B |        1.42 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,097.2 ns |  20.59 ns | 1.13 ns |  1.00 | 0.0343 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   582.1 ns |  24.86 ns | 1.36 ns |  0.53 | 0.0210 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   608.3 ns | 152.12 ns | 8.34 ns |  0.55 | 0.0210 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,197.8 ns |  64.38 ns | 3.53 ns |  1.09 | 0.0362 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,238.4 ns |  19.55 ns | 1.07 ns |  1.13 | 0.0362 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   460.8 ns |  81.22 ns | 4.45 ns |  0.42 | 0.0229 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   635.8 ns |  29.53 ns | 1.62 ns |  0.58 | 0.0505 |    1280 B |        1.42 |
