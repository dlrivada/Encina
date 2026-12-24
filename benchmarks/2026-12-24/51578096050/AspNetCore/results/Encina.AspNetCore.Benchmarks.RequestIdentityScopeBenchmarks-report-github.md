```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |   376.6 ns |   137.7 ns |   7.55 ns |  1.00 |    0.00 | 0.1736 | 0.0005 |   1.29 KB |        1.00 |
| AnonymousRequestScope     | 2,417.9 ns |   566.8 ns |  31.07 ns |  6.42 |    0.13 | 0.7286 | 0.0038 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 7,529.0 ns | 3,747.1 ns | 205.39 ns | 19.99 |    0.59 | 1.9760 | 0.0153 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 5,230.0 ns | 1,133.2 ns |  62.12 ns | 13.89 |    0.28 | 1.4648 |      - |   7.31 KB |        5.67 |
