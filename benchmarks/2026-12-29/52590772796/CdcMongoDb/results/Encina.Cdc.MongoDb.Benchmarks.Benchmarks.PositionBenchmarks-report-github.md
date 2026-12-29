```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 130.195 ns | 11.6531 ns | 0.6387 ns | 16.01 |    0.07 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   8.130 ns |  0.2295 ns | 0.0126 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 577.247 ns | 43.8136 ns | 2.4016 ns | 71.00 |    0.27 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 515.772 ns | 68.3907 ns | 3.7487 ns | 63.44 |    0.41 | 0.0601 |    1008 B |       42.00 |
