```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.921 ns |  3.012 ns | 0.1651 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 39.413 ns | 12.852 ns | 0.7045 ns |  5.70 |    0.15 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 31.003 ns |  4.145 ns | 0.2272 ns |  4.48 |    0.10 | 0.0091 |     152 B |        6.33 |
