```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.456 ns |  4.931 ns | 0.2703 ns | 16.87 |    0.25 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.076 ns |  1.931 ns | 0.1059 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 436.331 ns | 11.709 ns | 0.6418 ns | 71.82 |    1.08 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 390.937 ns | 25.913 ns | 1.4204 ns | 64.35 |    0.98 | 0.0601 |    1008 B |       42.00 |
