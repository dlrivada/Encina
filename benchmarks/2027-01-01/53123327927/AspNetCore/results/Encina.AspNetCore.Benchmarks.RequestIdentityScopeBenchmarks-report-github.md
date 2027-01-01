```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    502.7 ns |    62.41 ns |   3.42 ns |  1.00 |    0.00 | 0.1726 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,499.6 ns |   406.36 ns |  22.27 ns |  6.96 |    0.06 | 0.7286 | 0.0038 |      - |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 11,370.1 ns | 2,595.25 ns | 142.25 ns | 22.62 |    0.28 | 1.9684 | 0.0153 |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      |  7,981.7 ns | 1,632.00 ns |  89.46 ns | 15.88 |    0.18 | 0.8240 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
