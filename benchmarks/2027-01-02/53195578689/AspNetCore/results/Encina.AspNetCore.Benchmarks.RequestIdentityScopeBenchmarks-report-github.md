```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|-----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    785.2 ns |   125.0 ns |   6.85 ns |  1.00 |    0.00 | 0.1707 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,097.0 ns | 1,087.6 ns |  59.61 ns |  6.49 |    0.08 | 0.4044 | 0.0153 | 0.0153 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 17,435.6 ns | 2,675.0 ns | 146.62 ns | 22.21 |    0.23 | 1.0681 | 0.0610 | 0.0610 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 11,025.2 ns | 2,121.3 ns | 116.28 ns | 14.04 |    0.17 | 0.8850 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
