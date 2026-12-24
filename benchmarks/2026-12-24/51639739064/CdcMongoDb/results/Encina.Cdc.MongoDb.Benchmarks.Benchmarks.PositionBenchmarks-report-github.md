```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 118.744 ns | 12.892 ns | 0.7066 ns | 15.73 |    0.35 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.552 ns |  3.429 ns | 0.1879 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 652.055 ns | 43.905 ns | 2.4066 ns | 86.38 |    1.91 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 546.356 ns | 92.139 ns | 5.0504 ns | 72.38 |    1.69 | 0.0601 |    1008 B |       42.00 |
