```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    934.9 ns |    88.13 ns |  4.83 ns |  1.00 |    0.00 | 0.1726 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,291.5 ns | 1,046.66 ns | 57.37 ns |  5.66 |    0.06 | 0.3738 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 17,800.3 ns | 1,760.17 ns | 96.48 ns | 19.04 |    0.12 | 1.3123 |      - |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      | 10,918.5 ns | 1,644.87 ns | 90.16 ns | 11.68 |    0.10 | 0.9766 |      - |      - |   7.31 KB |        5.67 |
