```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.589 ns |  3.690 ns | 0.2023 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 60.035 ns | 30.234 ns | 1.6572 ns |  6.99 |    0.22 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 46.528 ns | 12.012 ns | 0.6584 ns |  5.42 |    0.13 | 0.0091 |     152 B |        6.33 |
