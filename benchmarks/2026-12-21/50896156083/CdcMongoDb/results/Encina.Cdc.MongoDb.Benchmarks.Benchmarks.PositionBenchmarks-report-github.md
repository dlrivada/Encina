```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 104.874 ns |  36.642 ns | 2.0084 ns | 17.26 |    0.42 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.079 ns |   2.285 ns | 0.1253 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 441.493 ns |  56.785 ns | 3.1126 ns | 72.64 |    1.36 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 402.295 ns | 106.538 ns | 5.8397 ns | 66.19 |    1.43 | 0.0601 |    1008 B |       42.00 |
