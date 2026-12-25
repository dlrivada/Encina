```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                    | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    630.5 ns |   7.00 ns |  10.48 ns |  1.00 |    0.00 | 0.1736 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  3,553.1 ns |  33.18 ns |  47.59 ns |  5.64 |    0.12 | 0.7286 | 0.0038 |      - |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 11,772.2 ns |  96.42 ns | 144.32 ns | 18.68 |    0.38 | 1.9684 | 0.0153 |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      |  8,387.9 ns | 112.48 ns | 168.36 ns | 13.31 |    0.34 | 0.8087 | 0.0305 | 0.0305 |   7.31 KB |        5.67 |
