```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.261 ns | 0.2497 ns | 0.3660 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 40.419 ns | 1.3993 ns | 2.0511 ns |  5.58 |    0.40 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 30.899 ns | 0.3625 ns | 0.5199 ns |  4.27 |    0.23 | 0.0091 |     152 B |        6.33 |
