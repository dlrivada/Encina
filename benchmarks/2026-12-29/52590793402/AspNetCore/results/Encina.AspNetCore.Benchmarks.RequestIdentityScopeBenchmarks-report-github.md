```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|-----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    752.6 ns |   143.0 ns |   7.84 ns |  1.00 |    0.00 | 0.1707 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,187.5 ns |   772.6 ns |  42.35 ns |  6.89 |    0.08 | 0.4425 | 0.0153 | 0.0153 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 17,320.5 ns | 1,584.5 ns |  86.85 ns | 23.02 |    0.23 | 1.0071 | 0.0305 | 0.0305 |   9.86 KB |        7.65 |
| CircuitActivityScope      | 10,458.1 ns | 2,309.3 ns | 126.58 ns | 13.90 |    0.19 | 0.9766 |      - |      - |   7.31 KB |        5.67 |
