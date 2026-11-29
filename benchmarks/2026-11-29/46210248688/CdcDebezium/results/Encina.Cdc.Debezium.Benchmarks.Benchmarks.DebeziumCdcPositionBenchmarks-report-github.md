```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.574 ns | 0.1233 ns | 0.1846 ns |  1.00 |    0.04 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 38.021 ns | 0.2142 ns | 0.3003 ns |  5.79 |    0.16 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 30.713 ns | 0.1050 ns | 0.1539 ns |  4.68 |    0.13 | 0.0091 |     152 B |        6.33 |
