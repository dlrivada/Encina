```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|-------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| RequestWithoutScope       |   495.3 ns | 115.8 ns |  6.35 ns |  1.00 |    0.00 | 0.1736 |      - |      - |   1.29 KB |        1.00 |
| AnonymousRequestScope     | 2,849.3 ns | 171.2 ns |  9.39 ns |  5.75 |    0.07 | 0.4349 | 0.0076 | 0.0076 |   3.64 KB |        2.82 |
| AuthenticatedRequestScope | 9,461.5 ns | 560.7 ns | 30.74 ns | 19.10 |    0.22 | 1.3275 |      - |      - |   9.86 KB |        7.65 |
| CircuitActivityScope      | 6,703.4 ns | 461.8 ns | 25.31 ns | 13.54 |    0.16 | 1.4648 |      - |      - |   7.31 KB |        5.67 |
