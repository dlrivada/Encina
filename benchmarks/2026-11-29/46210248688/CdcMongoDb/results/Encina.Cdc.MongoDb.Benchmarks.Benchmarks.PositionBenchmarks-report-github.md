```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.57GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 125.295 ns | 1.6031 ns | 2.3499 ns | 18.94 |    0.52 | 0.0010 |      96 B |        4.00 |
| CreatePosition   |   6.618 ns | 0.0928 ns | 0.1388 ns |  1.00 |    0.03 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 468.480 ns | 2.5313 ns | 3.6304 ns | 70.82 |    1.56 | 0.0119 |    1024 B |       42.67 |
| ToBytes          | 426.852 ns | 1.5521 ns | 2.3232 ns | 64.52 |    1.37 | 0.0119 |    1008 B |       42.00 |
