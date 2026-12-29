```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    743.3 ns |    90.70 ns |  4.97 ns |  1.00 |    0.00 | 0.1688 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  4,965.5 ns |   128.05 ns |  7.02 ns |  6.68 |    0.04 | 0.3967 | 0.0153 | 0.0153 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 17,282.9 ns | 1,328.04 ns | 72.79 ns | 23.25 |    0.16 | 1.3733 | 0.0610 | 0.0610 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 10,620.2 ns | 1,214.19 ns | 66.55 ns | 14.29 |    0.11 | 0.8698 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
