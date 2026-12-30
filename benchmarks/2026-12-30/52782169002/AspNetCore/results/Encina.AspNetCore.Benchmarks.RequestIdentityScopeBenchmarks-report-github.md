```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error     | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    501.0 ns |  77.10 ns |  4.23 ns |  1.00 |    0.00 | 0.1736 |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,407.2 ns |  85.18 ns |  4.67 ns |  6.80 |    0.05 | 0.7286 | 0.0038 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 11,002.2 ns | 343.64 ns | 18.84 ns | 21.96 |    0.16 | 1.9684 |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      |  7,507.0 ns | 557.41 ns | 30.55 ns | 14.98 |    0.12 | 1.4648 |      - |   7.31 KB |        5.67 |
