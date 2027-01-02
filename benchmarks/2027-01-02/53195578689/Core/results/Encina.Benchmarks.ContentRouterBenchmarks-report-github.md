```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,221.8 ns |   7.31 ns |  3.82 ns |  1.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   710.5 ns |   7.37 ns |  4.39 ns |  0.58 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   711.5 ns |   5.82 ns |  3.46 ns |  0.58 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,329.1 ns |  19.42 ns | 12.84 ns |  1.09 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,301.8 ns |   6.55 ns |  4.33 ns |  1.07 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   341.0 ns |   3.45 ns |  2.06 ns |  0.28 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   603.3 ns |  14.19 ns |  8.45 ns |  0.49 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,247.0 ns | 142.47 ns |  7.81 ns |  1.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   715.2 ns |  57.53 ns |  3.15 ns |  0.57 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   716.5 ns | 245.67 ns | 13.47 ns |  0.57 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,263.9 ns | 186.68 ns | 10.23 ns |  1.01 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,291.8 ns | 134.00 ns |  7.34 ns |  1.04 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   353.6 ns | 141.34 ns |  7.75 ns |  0.28 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   594.7 ns |  61.76 ns |  3.39 ns |  0.48 | 0.0763 |    1280 B |        1.23 |
