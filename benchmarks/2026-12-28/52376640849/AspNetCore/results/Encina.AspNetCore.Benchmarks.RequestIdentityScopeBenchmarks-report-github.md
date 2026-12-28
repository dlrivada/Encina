```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    765.3 ns |    27.86 ns |   1.53 ns |  1.00 |    0.00 | 0.1631 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,281.5 ns | 2,024.07 ns | 110.95 ns |  6.90 |    0.13 | 0.3815 | 0.0153 | 0.0153 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 17,773.5 ns | 2,062.78 ns | 113.07 ns | 23.23 |    0.13 | 1.0071 | 0.0305 | 0.0305 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 11,015.6 ns |   734.63 ns |  40.27 ns | 14.39 |    0.05 | 0.8392 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
