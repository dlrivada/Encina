```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    600.4 ns |   4.95 ns |   7.41 ns |  1.00 |    0.00 | 0.1659 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,895.8 ns |  60.85 ns |  89.19 ns |  6.49 |    0.17 | 0.4120 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 12,596.2 ns | 307.30 ns | 459.96 ns | 20.98 |    0.80 | 1.9684 |      - |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      |  9,029.8 ns |  97.10 ns | 142.32 ns | 15.04 |    0.30 | 1.2054 | 0.0153 | 0.0153 |   7.31 KB |        5.67 |
