```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 121.920 ns | 18.246 ns | 1.0001 ns | 15.52 |    0.18 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.857 ns |  1.512 ns | 0.0829 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 639.186 ns | 47.164 ns | 2.5852 ns | 81.36 |    0.79 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 556.271 ns | 66.411 ns | 3.6402 ns | 70.80 |    0.76 | 0.0601 |    1008 B |       42.00 |
