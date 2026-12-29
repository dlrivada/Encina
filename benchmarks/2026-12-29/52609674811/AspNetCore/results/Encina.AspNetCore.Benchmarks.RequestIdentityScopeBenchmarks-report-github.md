```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |------------:|------------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |    695.6 ns |    63.84 ns |   3.50 ns |  1.00 |    0.00 | 0.1726 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     |  5,588.9 ns |   317.69 ns |  17.41 ns |  8.03 |    0.04 | 0.4959 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 18,213.8 ns | 2,517.51 ns | 137.99 ns | 26.18 |    0.21 | 1.3123 |      - |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      | 11,498.8 ns | 1,225.80 ns |  67.19 ns | 16.53 |    0.11 | 1.4648 |      - |      - |   7.31 KB |        5.67 |
