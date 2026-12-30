```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.887 ns |  0.3551 ns | 0.0195 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 50.943 ns | 17.3534 ns | 0.9512 ns |  6.46 |    0.11 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 40.515 ns |  4.7883 ns | 0.2625 ns |  5.14 |    0.03 | 0.0018 |     152 B |        6.33 |
